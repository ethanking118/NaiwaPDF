"""Per-user bilingual terminology. The worker only inserts, never updates."""
import csv
import json
import os
import re
import sqlite3
import sys
import unicodedata
from contextlib import contextmanager
from pathlib import Path

DB = Path(os.environ["LOCALAPPDATA"])/"BabelDOC"/"economics.sqlite3"
SEEDS = []

def clean(s):
    return " ".join(unicodedata.normalize("NFKC",s).split())

def pair(en,zh):
    en,zh=clean(en),clean(zh)
    if not re.search("[a-zA-Z]",en) or not re.search("[一-鿿]",zh):
        raise ValueError("请填写英文术语和中文译法。")
    if max(len(en),len(zh))>160 or any(c in en+zh for c in "<>{}\x00"):
        raise ValueError("术语过长或含有无效符号。")
    return en.casefold(),en,zh

@contextmanager
def database():
    DB.parent.mkdir(parents=True,exist_ok=True)
    con=sqlite3.connect(DB,timeout=10)
    con.row_factory=sqlite3.Row
    try:
        with con:
            con.execute("BEGIN IMMEDIATE")
            if not con.execute("pragma user_version").fetchone()[0]:
                con.execute("CREATE TABLE terms(id INTEGER PRIMARY KEY AUTOINCREMENT,k TEXT UNIQUE,en TEXT,zh TEXT,origin TEXT)")
                con.execute("CREATE TABLE excluded(k TEXT PRIMARY KEY)")
                con.executemany("INSERT INTO terms(k,en,zh,origin) VALUES(?,?,?,'预置')",[pair(*p) for p in SEEDS])
                con.execute("pragma user_version=1")
            yield con
    finally:
        con.close()

def manage(req):
    with database() as con:
        action=req["action"]
        if action in ("save","delete"):
            i=int(req.get("id",0))
            old=con.execute("SELECT k FROM terms WHERE id=?",(i,)).fetchone()
            if (i or action=="delete") and not old:
                raise ValueError("条目已被删除，请刷新。")
            if action=="delete":
                con.execute("INSERT OR IGNORE INTO excluded VALUES(?)",(old[0],))
                con.execute("DELETE FROM terms WHERE id=?",(i,))
            else:
                data=pair(req["en"],req["zh"])
                if i:
                    if old[0]!=data[0]:
                        con.execute("INSERT OR IGNORE INTO excluded VALUES(?)",(old[0],))
                    con.execute("UPDATE terms SET k=?,en=?,zh=?,origin='手动' WHERE id=?",(*data,i))
                else:
                    con.execute("INSERT INTO terms(k,en,zh,origin) VALUES(?,?,?,'手动')",data)
                con.execute("DELETE FROM excluded WHERE k=?",(data[0],))
        elif action=="clear":
            con.execute("DELETE FROM terms")
            con.execute("DELETE FROM excluded")
        elif action=="import":
            with open(req["path"],encoding="utf-8-sig",newline="") as f:
                reader=csv.reader(f)
                if next(reader,None)!=["en","zh"]:
                    raise ValueError("CSV: en,zh")
                for r in reader:
                    if not r: continue
                    if len(r)!=2: raise ValueError("CSV: en,zh")
                    data=pair(*r)
                    con.execute("INSERT OR IGNORE INTO terms(k,en,zh,origin) VALUES(?,?,?,'手动')",data)
                    con.execute("DELETE FROM excluded WHERE k=?",(data[0],))
        elif action=="export":
            path=Path(req["path"])
            if path.suffix.lower()!=".csv": raise ValueError("CSV: en,zh")
            with path.open("w",encoding="utf-8-sig",newline="") as f:
                writer=csv.writer(f)
                writer.writerow(["en","zh"])
                for row in con.execute("SELECT en,zh FROM terms ORDER BY k"):
                    writer.writerow(["'"+v if v.startswith(("=","+","-","@")) else v for v in row])
        elif action!="list":
            raise ValueError("未知操作")
        return [dict(r) for r in con.execute("SELECT id,en,zh,origin FROM terms ORDER BY id DESC")]

def snapshot(stage,reverse):
    rows=manage({"action":"list"})
    pairs={}
    for row in sorted(rows,key=lambda r:r["origin"]!="手动"):
        a,b=row["en"],row["zh"]
        if reverse: a,b=b,a
        pairs.setdefault(a,b)
    if pairs:
        with (stage/"local.csv").open("w",newline="",encoding="utf-8") as f:
            writer=csv.writer(f)
            writer.writerow(["source","target"])
            writer.writerows(pairs.items())
    return pairs

def learn(stage,reverse):
    added=ignored=0
    with database() as con:
        for p in stage.glob("*.glossary.csv"):
            with p.open(encoding="utf-8-sig",newline="") as f:
                for r in csv.DictReader(f):
                    a,b=r["source"],r["target"]
                    try:
                        data=pair(b,a) if reverse else pair(a,b)
                    except ValueError:
                        ignored+=1
                        continue
                    cur=con.execute("INSERT OR IGNORE INTO terms(k,en,zh,origin) SELECT ?,?,?,'自动' WHERE NOT EXISTS(SELECT 1 FROM excluded WHERE k=?)",(*data,data[0]))
                    added+=cur.rowcount
                    ignored+=1-cur.rowcount
    return added,ignored

if __name__=="__main__":
    result={"error":"","rows":[]}
    try:
        result["rows"]=manage(json.loads(sys.stdin.buffer.readline().decode("utf-8-sig")))
    except sqlite3.IntegrityError:
        result["error"]="该英文术语已经存在，请直接编辑已有条目。"
    except ValueError as e:
        result["error"]=str(e)
    except Exception:
        result["error"]="无法读写本地术语库，请检查文件权限或稍后重试。"
    print(json.dumps(result,ensure_ascii=True))

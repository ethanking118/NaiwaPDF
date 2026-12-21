"""Per-user academic glossary, keyed by the direction of translation."""
import csv
import json
import os
import re
import sqlite3
import sys
import unicodedata
from contextlib import contextmanager
from pathlib import Path

DB = Path(os.environ["LOCALAPPDATA"]) / "BabelDOC" / "economics.sqlite3"
CODES = {code.lower(): code for code in "zh en zh-TW zh-HK ja ko fr pl ru pt-PT pt-BR vi de es it nl uk tr sv da fi no cs sk hu ro id ms el bg hr sl ca et lv lt sw is ga es-MX es-419 eu gl af sq bs sr-Latn sr-Cyrl mk be kk ky uz-Latn az-Latn ka hy mn tl cy la mt lb rm".split()}
HEADER = ["source_lang", "target_lang", "source_term", "target_term"]


def clean(text):
    return " ".join(unicodedata.normalize("NFC", text).split())


def language(code):
    code = clean(code)
    try:
        return CODES[code.lower()]
    except KeyError:
        raise ValueError("CSV 中存在无效的语言代码。") from None


def pair(source_lang, target_lang, source, target):
    source_lang, target_lang = language(source_lang), language(target_lang)
    if source_lang == target_lang:
        raise ValueError("原文语言与译文语言必须不同。")
    source, target = clean(source), clean(target)
    if not source or not target:
        raise ValueError("请填写原文术语和译文术语。")
    if max(len(source), len(target)) > 160 or any(c in source + target for c in "<>{}\x00"):
        raise ValueError("术语过长或含有无效符号。")
    return source_lang, target_lang, unicodedata.normalize("NFKC", source).casefold(), source, target


@contextmanager
def database():
    DB.parent.mkdir(parents=True, exist_ok=True)
    con = sqlite3.connect(DB, timeout=10)
    con.row_factory = sqlite3.Row
    try:
        with con:
            con.execute("BEGIN IMMEDIATE")
            version = con.execute("PRAGMA user_version").fetchone()[0]
            if version <= 1:
                if version == 1:
                    con.execute("ALTER TABLE terms RENAME TO legacy_terms")
                    con.execute("ALTER TABLE excluded RENAME TO legacy_excluded")
                con.execute("""CREATE TABLE terms(
                    id INTEGER PRIMARY KEY AUTOINCREMENT,
                    source_lang TEXT NOT NULL, target_lang TEXT NOT NULL, k TEXT NOT NULL,
                    source_term TEXT NOT NULL, target_term TEXT NOT NULL, origin TEXT NOT NULL,
                    UNIQUE(source_lang,target_lang,k))""")
                con.execute("""CREATE TABLE excluded(
                    source_lang TEXT NOT NULL,target_lang TEXT NOT NULL,k TEXT NOT NULL,
                    PRIMARY KEY(source_lang,target_lang,k))""")
                if version == 1:
                    con.execute("""INSERT INTO terms(id,source_lang,target_lang,k,source_term,target_term,origin)
                                   SELECT id,'en','zh',k,en,zh,origin FROM legacy_terms""")
                    con.execute("INSERT INTO excluded SELECT 'en','zh',k FROM legacy_excluded")
                    con.execute("DROP TABLE legacy_terms")
                    con.execute("DROP TABLE legacy_excluded")
                con.execute("PRAGMA user_version=2")
            if version > 2:
                raise ValueError("请使用新版软件打开此词库。")
            yield con
    finally:
        con.close()


def write_term(con, data, origin, overwrite_exclusion=False):
    if not overwrite_exclusion and con.execute(
        "SELECT 1 FROM excluded WHERE source_lang=? AND target_lang=? AND k=?", data[:3]
    ).fetchone():
        return 0
    result = con.execute("""INSERT OR IGNORE INTO terms
        (source_lang,target_lang,k,source_term,target_term,origin) VALUES(?,?,?,?,?,?)""", (*data, origin))
    if overwrite_exclusion:
        con.execute("DELETE FROM excluded WHERE source_lang=? AND target_lang=? AND k=?", data[:3])
    return result.rowcount


def safe_cell(value):
    return "'" + value if value.startswith(("=", "+", "-", "@", "'")) else value


def imported_cell(value):
    return value[1:] if value.startswith(("'=", "'+", "'-", "'@", "''")) else value


def import_csv(con, path):
    with open(path, encoding="utf-8-sig", newline="") as f:
        reader = csv.reader(f, strict=True)
        header = next(reader, None)
        if header not in (["en", "zh"], HEADER):
            raise ValueError("CSV 表头须使用模板格式或 en,zh。")
        for row in reader:
            if not row or not any(v.strip() for v in row):
                continue
            values = ["en", "zh", *row] if header == ["en", "zh"] else row
            if len(values) != 4:
                raise ValueError("CSV 每行列数须与表头一致。")
            data = pair(*values[:2], *map(imported_cell, values[2:]))
            write_term(con, data, "手动", overwrite_exclusion=True)


def manage(req):
    with database() as con:
        action = req["action"]
        if action in ("save", "delete"):
            i = int(req.get("id", 0))
            old = con.execute("SELECT source_lang,target_lang,k FROM terms WHERE id=?", (i,)).fetchone()
            if (i or action == "delete") and not old:
                raise ValueError("条目已被删除，请刷新。")
            if action == "delete":
                con.execute("INSERT OR IGNORE INTO excluded VALUES(?,?,?)", tuple(old))
                con.execute("DELETE FROM terms WHERE id=?", (i,))
            else:
                data = pair(req["source_lang"], req["target_lang"], req["source_term"], req["target_term"])
                if i:
                    if tuple(old) != data[:3]:
                        con.execute("INSERT OR IGNORE INTO excluded VALUES(?,?,?)", tuple(old))
                    con.execute("""UPDATE terms SET source_lang=?,target_lang=?,k=?,source_term=?,
                                   target_term=?,origin='手动' WHERE id=?""", (*data, i))
                else:
                    con.execute("""INSERT INTO terms(source_lang,target_lang,k,source_term,target_term,origin)
                                   VALUES(?,?,?,?,?,'手动')""", data)
                con.execute("DELETE FROM excluded WHERE source_lang=? AND target_lang=? AND k=?", data[:3])
        elif action == "clear":
            con.execute("DELETE FROM terms")
            con.execute("DELETE FROM excluded")
        elif action == "import":
            import_csv(con, req["path"])
        elif action == "export":
            path = Path(req["path"])
            if path.suffix.lower() != ".csv":
                raise ValueError("请选择 .csv 文件。")
            with path.open("w", encoding="utf-8-sig", newline="") as f:
                writer = csv.writer(f)
                writer.writerow(HEADER)
                for row in con.execute("SELECT source_lang,target_lang,source_term,target_term FROM terms ORDER BY source_lang,target_lang,k"):
                    writer.writerow([*row[:2], *map(safe_cell, row[2:])])
        elif action != "list":
            raise ValueError("未知操作")
        return [dict(row) for row in con.execute("""SELECT id,source_lang,target_lang,source_term AS en,target_term AS zh,origin
                                                   FROM terms ORDER BY id DESC""")]


def snapshot(stage, source_lang, target_lang):
    with database() as con:
        rows = con.execute("""SELECT source_lang,source_term,target_term FROM terms
            WHERE (source_lang=? AND target_lang=?) OR (source_lang=? AND target_lang=?)
            ORDER BY (source_lang=?) DESC, (origin='手动') DESC,id""",
            (source_lang, target_lang, target_lang, source_lang, source_lang)).fetchall()
        excluded = {r[0] for r in con.execute(
            "SELECT k FROM excluded WHERE source_lang=? AND target_lang=?", (source_lang, target_lang))}
    pairs = {}
    seen = set()
    for src, term, translation in rows:
        if src != source_lang:
            term, translation = translation, term
        key = unicodedata.normalize("NFKC", term).casefold()
        if key not in excluded and key not in seen:
            pairs[term] = translation
            seen.add(key)
    if pairs:
        with (stage / "local.csv").open("w", newline="", encoding="utf-8") as f:
            writer = csv.writer(f)
            writer.writerow(["source", "target"])
            writer.writerows(pairs.items())
    return pairs


def learn(stage, source_lang, target_lang):
    added = ignored = 0
    with database() as con:
        for path in stage.glob("*.glossary.csv"):
            with path.open(encoding="utf-8-sig", newline="") as f:
                for row in csv.DictReader(f):
                    try:
                        data = pair(source_lang, target_lang, row["source"], row["target"])
                    except (KeyError, ValueError):
                        ignored += 1
                        continue
                    inserted = write_term(con, data, "自动")
                    added += inserted
                    ignored += 1 - inserted
    return added, ignored


if __name__ == "__main__":
    result = {"error": "", "rows": []}
    try:
        result["rows"] = manage(json.loads(sys.stdin.buffer.readline().decode("utf-8-sig")))
    except sqlite3.IntegrityError:
        result["error"] = "这组语言中已有相同的原文术语，请编辑已有条目。"
    except (UnicodeError, csv.Error):
        result["error"] = "请使用 UTF-8 编码的 CSV 文件。"
    except ValueError as e:
        result["error"] = str(e)
    except Exception:
        result["error"] = "无法读写本地术语库，请检查文件权限或稍后重试。"
    print(json.dumps(result, ensure_ascii=True))

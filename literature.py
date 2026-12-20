"""Check translated columns separately, excluding original half of side-by-side output."""
import re
import pymupdf as fitz

def audit(path, pages="", dual=False):
    selected=set()
    for part in pages.split(",") if pages else []:
        pair=list(map(int,part.split("-")))
        selected.update(range(pair[0],min(100000,pair[-1])+1))
    rows=[]
    with fitz.open(path) as pdf:
        for i,page in enumerate(pdf,1):
            if selected and i not in selected:
                continue
            area=page.rect
            if dual:
                area.x0=area.width/2
            blocks=page.get_text("blocks",clip=area)
            found=[]
            for x,y,r,b,t,*_ in blocks:
                if len(re.findall(r"[A-Za-z]{3,}",t))<13 or len(re.findall("[一-龥]",t))>3:
                    continue
                col="通栏" if r-x>area.width*.60 else ("左侧" if (x+r)/2<area.x0+area.width/2 else "右侧")
                found.append((col,y," ".join(t.split())[:84]))
            if found:
                whole=not re.search("[一-龥]","".join(x[4] for x in blocks))
                rows.append((i,whole,sorted(found)))
    return rows

def report(rows):
    lines=["英文残留检查 · PDF 文件页码","按文本块标记，可能包含有意保留的出版信息、参考文献和变量。请对照原文复核。"]
    for i,whole,found in rows:
        lines.append(f"\n第 {i} 页 · "+("未检测到中文" if whole else "局部英文残留"))
        lines.extend(f"  {col} · 距页顶 {int(y)} pt    {snippet}" for col,y,snippet in found)
    return "\n".join(lines)

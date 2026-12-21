def arrange(width, sizes):
    x=y=row=0; out=[]
    for w,h in sizes:
        h=max(1,round(h*min(width,w)/w)); w=min(width,w)
        if x+w>width: x=0; y+=row+2; row=0
        out.append((x,y,w,h)); x+=w+2; row=max(row,h)
    return out
if __name__=='__main__':
    for width in (230,1200):
        assert all(x+w<=width for x,y,w,h in arrange(width,[(468,60),(300,120),(234,60),(120,90)]))
    print('layout design OK')

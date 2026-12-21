def region(w,h,tw,th,zoom,x,y):
    scale=min(w/tw,h/th)/zoom
    cw,ch=tw*scale,th*scale
    return ((w-cw)*x,(h-ch)*y,cw,ch)
if __name__=='__main__':
    for tw,th in [(468,60),(234,60),(120,90),(300,120)]:
        a=region(80,40,tw,th,2,0,0)
        assert abs(a[2]/a[3]-tw/th)<1e-9
    print('crop design OK')

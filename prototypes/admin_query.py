# 查询交互设计模型
rows=[(1,'黑胶试听会','深夜唱片行','音乐',1),(48,'下架样例','广告主','综合',0)]
def query(q,state=-1):
    return [r[0] for r in rows if (state==-1 or state==r[4]) and (any(q.casefold() in v.casefold() for v in r[1:4]) or (q.isdecimal() and int(q)==r[0]))]
if __name__=='__main__':
    assert query('0001')==[1] and query('音乐')==[1] and query('不存在')==[]
    print('query design OK')

# 广告结点与首指针设计

## 1. 结点和库的结构

每个广告对应一个结点，结点里放广告信息、素材字节和下一条的地址：

```c
typedef struct Node {
    Info ad;                  /* 编号、标题、广告主、分类、宽高、状态 */
    uint32_t length;          /* 素材字节数 */
    unsigned char *pixels;    /* 素材缓冲区，指向裁剪后的 PNG 或 GIF */
    struct Node *next;        /* 指向下一条 */
} Node;

typedef struct {
    Node *head;               /* 指向第一条 */
} Store;
```

整个广告库只用一个首指针 `head` 记住第一条，其余结点靠各自的 `next` 串起来。

## 2. 三个编号画出 head、next 和 NULL

① `head`：库的首指针，只有一份，指向第一条结点。
② `next`：每个结点自己的指针，指向下一条结点。
③ `NULL`：最后一条结点的 `next` 的值，表示链表到头。

三条广告时（以编号 1、2、48 为例，48 是下架广告）：

```
① head
   |
   v
+--------------+    +--------------+    +--------------+
| ad.id   = 1  |    | ad.id   = 2  |    | ad.id   = 48 |
| length       |    | length       |    | length       |
| pixels  ---- |    | pixels  ---- |    | pixels  ---- |
| next    -----+--->| next    -----+--->| next    -----+---> ③ NULL
+--------------+    +--------------+    +--------------+
        ^                   ^                   ^
        | ② next            | ② next            | ② next
```

空库时只有 `head`，它是空指针：

```
① head ---> ③ NULL
```

## 3. 素材缓冲区由哪个结点释放

素材缓冲区 `pixels` 归**各自所在的结点**所有，由这个结点自己释放，不由 `head` 统一释放，也不由别的结点代放。

释放函数 `dispose_node` 只处理一个结点：先释放它的 `pixels`，再释放结点本身。

```c
static void dispose_node(Node *n) {
    if (n) {
        free(n->pixels);   /* 先释放本结点拥有的素材缓冲区 */
        free(n);           /* 再释放结点本身 */
    }
}
```

释放整条链时，`store_free` 从头遍历，每个结点调用一次 `dispose_node`：

```c
API void store_free(Store *s) {
    if (!s) return;
    Node *n = s->head;
    while (n) {
        Node *next = n->next;   /* 先把下一条存起来 */
        dispose_node(n);        /* 再释放当前结点和它的 pixels */
        n = next;
    }
    free(s);
}
```

为什么要先存 `next`：一旦 `dispose_node(n)` 执行完，当前结点这块内存就没了，再读 `n->next` 会读到已释放的内存。所以必须先记住下一条地址，再释放当前结点。

三种会释放素材的场合：

| 场合 | 释放的结点 | 说明 |
|---|---|---|
| 关闭或换库 `store_free` | 每个结点轮流 | 逐个释放自己的 `pixels` |
| 删除成功 | 被摘下的那个旧结点 | 写盘成功后才释放 |
| 修改成功 | 被替换掉的旧结点 | 新结点带新的 `pixels` |

删除或修改写盘失败时，旧结点要接回链表，此时**不能**释放它，否则内存里的记录也丢了。

/* Stable merge sort relinks nodes without moving the media bytes. */
static int compare(Node *a,Node *b,int key){
    if(key==1)return _wcsicmp(a->ad.title,b->ad.title);
    if(key==2)return a->ad.width*a->ad.height-b->ad.width*b->ad.height;
    return (a->ad.id>b->ad.id)-(a->ad.id<b->ad.id);
}
static Node *sort_nodes(Node *first,int key,int reverse){
    if(!first||!first->next)return first;
    Node *mid=first,*fast=first->next;
    while(fast && fast->next){mid=mid->next;fast=fast->next->next;}
    Node *b=mid->next;mid->next=NULL;
    Node *a=sort_nodes(first,key,reverse);b=sort_nodes(b,key,reverse);
    Node *head=NULL,**tail=&head;
    while(a && b){
        int c=compare(a,b,key);
        Node **pick=(reverse?c>=0:c<=0)?&a:&b;
        *tail=*pick;*pick=(*pick)->next;tail=&(*tail)->next;
    }
    *tail=a?a:b;return head;
}
API void store_sort(Store *s,int key,int reverse){s->head=sort_nodes(s->head,key,reverse);}

/* Optional native test: gcc -std=c11 tests/list_regression.c src/adstore.c -o list_test.exe */
#include <assert.h>
#include <wchar.h>
#include "../src/adstore_interface.h"
int main(void){
 Store *s=store_new(); assert(s); Info a={0}; a.width=468;a.height=60;a.active=1;
 wcscpy(a.title,L"test");wcscpy(a.owner,L"owner");wcscpy(a.category,L"cat");
 unsigned char payload=1;int ids[8];
 for(int i=1;i<=3;i++){a.id=i;assert(store_change(s,0,&a,&payload,1,NULL));}
 assert(!store_change(s,0,&a,&payload,1,NULL));
 store_sort(s,0,1);
 assert(store_query(s,L"",-1,ids,8)==3 && ids[0]==3 && ids[2]==1);
 store_sort(s,1,0); /* equal titles keep the previous order */
 assert(store_query(s,L"test",1,ids,8)==3 && ids[0]==3);
 store_sort(s,0,0);
 a.id=1;assert(store_change(s,2,&a,NULL,0,NULL));
 a.id=3;assert(store_change(s,2,&a,NULL,0,NULL));
 a.id=2;assert(!store_change(s,2,&a,NULL,0,L"nonexistent-dir-for-list-test/never.adb"));
 assert(store_query(s,L"",-1,ids,8)==1&&ids[0]==2);
 assert(store_change(s,2,&a,NULL,0,NULL)); assert(store_query(s,L"",-1,ids,8)==0);
 store_free(s);return 0;
}

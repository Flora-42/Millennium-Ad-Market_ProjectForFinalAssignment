#ifndef MARKET_ADSTORE_INTERFACE_H
#define MARKET_ADSTORE_INTERFACE_H

/* Interface contract for Windows x64. Students implement the functions in C. */
#include <stdint.h>
#include <stddef.h>

#ifdef _WIN32
#define AD_API __declspec(dllexport)
#else
#define AD_API
#endif

typedef struct {
    int32_t id, width, height, active;
    wchar_t title[81], owner[65], category[41];
} Info;

typedef struct Store Store;

/* A Store owns the list and media. */
AD_API Store *store_new(void);
AD_API void store_free(Store *store);
AD_API int store_get(Store *store, int id, Info *out, void **bytes, int *len);
AD_API int store_query(Store *store, const wchar_t *query, int state, int *ids, int cap);
AD_API void store_stats(Store *store, int *six_counts);
AD_API void store_sort(Store *store, int key, int reverse);
AD_API int store_save(Store *store, const wchar_t *path);
AD_API Store *store_load(const wchar_t *path);
AD_API int store_change(Store *store, int op, const Info *ad,
                        const void *media, int size, const wchar_t *path);

/* change: op 0 insert, 1 edit, 2 delete. A null path changes memory only.
   get: bytes belongs to the store, and is valid until the record changes.
   query: state -1 all, 0 inactive, 1 active. Return total matching count.
   sort: key 0 id, 1 title, 2 area. reverse 0 ascending, 1 descending.
   stats: total, active, 468x60, 234x60, 120x90, 300x120.
   load returns NULL on failure. get/change/save return 1 on success, else 0. */
#endif

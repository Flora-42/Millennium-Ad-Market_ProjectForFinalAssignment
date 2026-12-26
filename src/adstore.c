#define UNICODE
#include <windows.h>
#include <stdint.h>
#include <stdio.h>
#include <stdlib.h>
#include <wchar.h>
#include <string.h>
#include <io.h>
#define API __declspec(dllexport)
#define MAX_BLOB (16u * 1024u * 1024u)
#define MAX_DB   (160u * 1024u * 1024u)
#define MAX_ROWS 4096

#include "adstore_interface.h"
typedef struct Node {
    Info ad;
    uint32_t length;
    unsigned char *pixels;
    struct Node *next;
} Node;

struct Store { Node *head; };

_Static_assert(sizeof(Info) == 392, "Info layout changed");
static const char magic[8] = {'A','D','W','A','L','L','0','1'};
static void dispose_node(Node *n) {
    if (n) { free(n->pixels); free(n); }
}

static int valid(const Info *a) {
    return a && a->id > 0 && a->id < INT32_MAX &&
        (a->active == 0 || a->active == 1) &&
        ((a->width == 468 && a->height == 60) ||
         (a->width == 234 && a->height == 60) ||
         (a->width == 120 && a->height == 90) ||
         (a->width == 300 && a->height == 120)) &&
        a->title[0] && a->owner[0] && a->category[0] &&
        wmemchr(a->title, 0, 81) && wmemchr(a->owner, 0, 65) &&
        wmemchr(a->category, 0, 41);
}
API Store *store_new(void) {
    return (Store *)calloc(1, sizeof(Store));
}

API void store_free(Store *s) {
    if (!s) return;
    Node *cur = s->head;
    while (cur) {
        Node *next = cur->next;
        dispose_node(cur);
        cur = next;
    }
    free(s);
}

API int store_get(Store *s, int id, Info *out, void **bytes, int *len) {
    if (!s || !out) return 0;
    for (Node *n = s->head; n; n = n->next) {
        if (n->ad.id == id) {
            *out = n->ad;
            if (bytes) *bytes = n->pixels;
            if (len) *len = (int)n->length;
            return 1;
        }
    }
    return 0;
}
static int contains(const wchar_t *s, const wchar_t *q) {
    if (!*q) return 1;
    int len = (int)wcslen(q);
    for (; *s; s++) if (_wcsnicmp(s, q, len) == 0) return 1;
    return 0;
}

API int store_query(Store *s, const wchar_t *q, int state, int *ids, int cap) {
    if (!s || !q) return 0;
    int count = 0;
    wchar_t *end = NULL;
    long number = wcstol(q, &end, 10);
    int has_id = *q && end && !*end && number > 0 && number < INT32_MAX;
    for (Node *n = s->head; n; n = n->next) {
        if ((state < 0 || state == n->ad.active) &&
            (contains(n->ad.title, q) || contains(n->ad.owner, q) ||
             contains(n->ad.category, q) || (has_id && number == n->ad.id))) {
            if (count < cap) ids[count] = n->ad.id;
            count++;
        }
    }
    return count;
}

API void store_stats(Store *s, int *v) {
    if (!v) return;
    memset(v, 0, sizeof(int) * 6);
    if (!s) return;
    for (Node *n = s->head; n; n = n->next) {
        v[0]++;
        v[1] += n->ad.active;
        int i = n->ad.width == 468 ? 2 : n->ad.width == 234 ? 3 :
                n->ad.width == 120 ? 4 : 5;
        v[i]++;
    }
}
/* Return the link that holds the record, or the empty tail link. */
static Node **locate(Store *s, int id) {
    Node **link = &s->head;
    while (*link && (*link)->ad.id != id) link = &(*link)->next;
    return link;
}
#include "adstore_sort.inc"
#include "adstore_file.inc"

API int store_change(Store *s, int op, const Info *ad,
                     const void *bytes, int length, const wchar_t *path) {
    if (!s || !ad || op < 0 || op > 2) return 0;

    Node *prev = NULL, *cur = s->head;
    while (cur && cur->ad.id != ad->id) { prev = cur; cur = cur->next; }
    Node *old = cur;

    if ((op == 0 && old) || (op != 0 && !old)) return 0;

    Node *fresh = NULL;
    if (op != 2) {
        if (!valid(ad) || !bytes || length <= 0 || (unsigned)length > MAX_BLOB) return 0;
        fresh = (Node *)calloc(1, sizeof(Node));
        if (!fresh) return 0;
        fresh->pixels = (unsigned char *)malloc((size_t)length);
        if (!fresh->pixels) { free(fresh); return 0; }
        fresh->ad = *ad;
        fresh->length = (uint32_t)length;
        memcpy(fresh->pixels, bytes, (size_t)length);
        fresh->next = old ? old->next : NULL;
    }

    Node **slot = prev ? &prev->next : &s->head;
    Node *saved = *slot;
    *slot = fresh ? fresh : (old ? old->next : NULL);

    if (path && !store_save(s, path)) {
        *slot = saved;
        dispose_node(fresh);
        return 0;
    }
    dispose_node(old);
    return 1;
}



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

typedef struct {
    int32_t id, width, height, active;
    wchar_t title[81], owner[65], category[41];
} Info;
typedef struct Node {
    Info ad;
    uint32_t length;
    unsigned char *pixels;
    struct Node *next;
} Node;

typedef struct { Node *head; } Store;

_Static_assert(sizeof(Info) == 392, "Info layout changed");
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

static Node *append_tail(Store *s, const Info *ad, const void *bytes, int length) {
    if (!s || !ad || !bytes || length <= 0) return NULL;
    Node *n = (Node *)calloc(1, sizeof(Node));
    if (!n) return NULL;
    n->pixels = (unsigned char *)malloc((size_t)length);
    if (!n->pixels) { free(n); return NULL; }
    n->ad = *ad;
    n->length = (uint32_t)length;
    memcpy(n->pixels, bytes, (size_t)length);
    n->next = NULL;
    if (!s->head) {
        s->head = n;
    } else {
        Node *cur = s->head;
        while (cur->next) cur = cur->next;
        cur->next = n;
    }
    return n;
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


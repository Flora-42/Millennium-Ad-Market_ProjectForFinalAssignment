/* ===== 工具函数 ===== */
static int read_n(FILE *f, void *p, size_t n){
    return fread(p, 1, n, f) == n;
}
static int write_n(FILE *f, const void *p, size_t n){
    return fwrite(p, 1, n, f) == n;
}
static uint32_t hash_bytes(uint32_t h, const void *buf, size_t n){
    const unsigned char *p = buf;
    while (n--) h = (h ^ *p++) * 16777619u;
    return h;
}
static uint32_t check(Node *n){
    return hash_bytes(hash_bytes(2166136261u, &n->ad, sizeof(Info)), n->pixels, n->length);
}
static const uint32_t record_extra = sizeof(Info) + 8;

/* ===== B4：保存（临时文件 + 原子替换） ===== */
API int store_save(Store *s, const wchar_t *path){
    if (!s || !path || !*path) return 0;
    uint32_t count = 0;
    uint64_t total = 12;
    for (Node *n = s->head; n; n = n->next) {
        count++;
        total += record_extra + n->length;
    }
    if (total > MAX_DB || count > MAX_ROWS) return 0;
    size_t chars = wcslen(path) + 64;
    wchar_t *tmp = calloc(chars, sizeof(wchar_t));
    if (!tmp) return 0;
    swprintf(tmp, chars, L"%ls.%lu.%llu.tmp", path, GetCurrentProcessId(), GetTickCount64());
    FILE *f = _wfopen(tmp, L"wbx");
    if (!f) { free(tmp); return 0; }
    int ok = write_n(f, magic, 8) && write_n(f, &count, 4);
    for (Node *n = s->head; ok && n; n = n->next) {
        uint32_t hash = check(n);
        ok = write_n(f, &n->ad, sizeof(Info)) && write_n(f, &n->length, 4)
          && write_n(f, &hash, 4) && write_n(f, n->pixels, n->length);
    }
    if (ok) ok = fflush(f) == 0 && _commit(_fileno(f)) == 0;
    if (fclose(f) != 0) ok = 0;
    if (ok) ok = MoveFileExW(tmp, path, MOVEFILE_REPLACE_EXISTING | MOVEFILE_WRITE_THROUGH) != 0;
    if (!ok) DeleteFileW(tmp);
    free(tmp);
    return ok;
}

/* ===== B3：加载（读进新链表，全通过才接管） ===== */
API Store *store_load(const wchar_t *path){
    if (!path || !*path) return NULL;
    FILE *f = _wfopen(path, L"rb");
    if (!f) return NULL;
    __int64 size = _filelengthi64(_fileno(f));
    char header[8];
    uint32_t count = 0;
    Store *s = store_new();
    int ok = s && size >= 12 && size <= MAX_DB
          && read_n(f, header, 8) && !memcmp(header, magic, 8)
          && read_n(f, &count, 4) && count <= MAX_ROWS;
    Node **tail = s ? &s->head : NULL;
    for (uint32_t i = 0; ok && i < count; i++) {
        Node *n = calloc(1, sizeof(Node));
        uint32_t expected = 0;
        ok = n && read_n(f, &n->ad, sizeof(Info)) && valid(&n->ad)
          && !*locate(s, n->ad.id)
          && read_n(f, &n->length, 4) && n->length > 0 && n->length <= MAX_BLOB
          && read_n(f, &expected, 4);
        if (ok) {
            n->pixels = malloc(n->length);
            ok = n->pixels && read_n(f, n->pixels, n->length) && check(n) == expected;
        }
        if (ok) { *tail = n; tail = &n->next; }
        else dispose_node(n);
    }
    if (ok) ok = fgetc(f) == EOF && !ferror(f);
    fclose(f);
    if (!ok) { store_free(s); return NULL; }
    return s;
}
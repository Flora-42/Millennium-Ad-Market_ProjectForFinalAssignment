# -*- coding: utf-8 -*-
"""
ADB 广告库只读校验工具（B1）
-------------------------------------------------
用途：检查 .adb 文件是否符合「千禧广告大集市」ADB 版本 01 协议，
      并把每条记录的元信息打印出来，供人工核对。

运行环境：Python 3，无需安装第三方库。
使用方法（在仓库根目录执行）：
      python tools/inspect_adb.py samples/千禧广告集市.adb

来源说明：本脚本由参考工程拆分，借助 AI 补全注释与函数说明后整理；
          已在本机实际运行验证，输出记录均为真实结果。
"""
import struct          # 用于按小端字节序解析二进制整数
import sys             # 用于读取命令行参数
from pathlib import Path

MAX_SIZE = 160 * 1024 * 1024   # 文件最大 160MB，防止误读超大文件
MAX_ROWS = 4096                # 记录数上限，防止伪造条数导致死循环
MAGIC = b'ADWALL01'            # 文件头 8 字节标识
VALID_SIZES = ((468, 60), (234, 60), (120, 90), (300, 120))  # 四种合法版位


def read_adb(path):
    """
    读取并校验一个 .adb 文件。

    参数：path —— 广告库文件路径（字符串或 Path）
    返回：rows 字典，格式为 {编号: (宽, 高, 是否在投, 392字节Info, 素材字节)}
    异常：校验任何一步失败都抛 ValueError，调用方据此判定「坏库」。
    """
    data = Path(path).read_bytes()

    # 1) 检查文件头与整体大小：至少要 12 字节（8 标识 + 4 条数）
    if len(data) < 12 or len(data) > MAX_SIZE or data[:8] != MAGIC:
        raise ValueError('bad header/size')  # 标识不对或文件太小/太大

    # 2) 读取记录条数（4 字节无符号整数），防止条数被篡改得过大
    (count,) = struct.unpack_from('<I', data, 8)
    if count > MAX_ROWS:
        raise ValueError('too many rows')

    pos = 12          # 从文件头之后开始逐条读
    rows = {}         # 用字典按编号去重，重复编号会被发现

    for _ in range(count):
        # 每条记录至少 392(Info) + 4(素材长度) + 4(校验值) = 400 字节
        if pos + 400 > len(data):
            raise ValueError('truncated record')  # 记录被截断

        info = data[pos:pos + 392]
        number, w, h, active = struct.unpack_from('<4i', info)  # 四个 int：编号/宽/高/状态
        size, expected = struct.unpack_from('<II', data, pos + 392)  # 素材长度、记录校验值
        pos += 400

        # 3) 字段合法性：编号为正且唯一、状态是 0/1、尺寸必须是四种版位之一
        if (not 0 < number < 2147483647 or number in rows
                or active not in (0, 1) or (w, h) not in VALID_SIZES):
            raise ValueError('bad fields')

        # 4) 文本字段校验：标题81、广告主65、分类41 个 UTF-16LE 单元，
        #    首字符非空且中间必须以 0 结尾（防止越界读）
        for start, end in ((16, 178), (178, 308), (308, 390)):
            chars = struct.unpack('<' + 'H' * ((end - start) // 2), info[start:end])
            if not chars[0] or 0 not in chars:
                raise ValueError('bad text')

        # 5) 素材长度校验：大于 0、不超过 16MB，且文件里确实有这么多字节
        if not 0 < size <= 16 * 1024 * 1024 or pos + size > len(data):
            raise ValueError('bad media length')
        media = data[pos:pos + size]
        pos += size

        # 6) 记录校验：对 Info 392 字节 + 素材字节算 32 位 FNV-1a，比对文件里的值
        value = 2166136261  # FNV-1a 偏移基数
        for byte in info + media:
            value = ((value ^ byte) * 16777619) & 0xffffffff
        if value != expected:
            raise ValueError('checksum mismatch')

        rows[number] = (w, h, active, info, media)

    # 7) 结尾不能有多余字节，否则说明文件被拼接/损坏
    if pos != len(data):
        raise ValueError('trailing bytes')
    return rows


if __name__ == '__main__':
    # 命令行入口：打印总条数、在投条数，以及每条的编号/尺寸/状态/素材字节数
    rows = read_adb(sys.argv[1])
    print('total:', len(rows), 'active:', sum(v[2] for v in rows.values()))
    for number in sorted(rows):
        w, h, active, _, media = rows[number]
        print(number, w, h, active, len(media))

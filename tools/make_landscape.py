# -*- coding: utf-8 -*-
"""
Подготовка ландшафта для сцены "Зона" из OBJ, извлеченного из игры.

1. Читает исходный ландшафт (грубая треугольная сетка в координатах игрового мира).
2. Находит дыры (внутренние контуры сетки) и заделывает их плоскостью на уровне плато.
3. Переносит начало координат в центр территории сцены и опускает плато на y = 0.
4. Выравнивает территорию сцены (плоский прямоугольник + плавный переход к рельефу),
   чтобы здания, забор и бетонная площадка стояли на идеально ровной земле.
5. Пересчитывает рельеф в регулярную сетку (шаг 2 м), считает нормали,
   планарные текстурные координаты (для текстуры травы) и записывает OBJ.
За пределами исходного ландшафта рельеф продолжается и плавно выравнивается до уровня плато.

Запуск:  python make_landscape.py landscape.obj Models/zone/landscape.obj
"""
import sys, collections
import numpy as np
from matplotlib.path import Path
from matplotlib.tri import Triangulation, LinearTriInterpolator
from scipy import ndimage

SRC = sys.argv[1] if len(sys.argv) > 1 else 'landscape.obj'
DST = sys.argv[2] if len(sys.argv) > 2 else 'landscape_scene.obj'

ORIGIN_X, ORIGIN_Z = -122.0, 378.0      # точка исходного ландшафта, которая становится центром сцены
GROUND = -30.17                         # уровень плато с дырами (станет y = 0)
HALF = 140.0                            # половина размера сетки (туман заканчивается на 130)
STEP = 2.0                              # шаг сетки, м
FLAT = (-27.0, 27.0, -21.0, 32.0)       # плоская территория: x0, x1, z0, z1 (забор, казарма, дорога)
BLEND = 12.0                            # ширина плавного перехода от ровной территории к рельефу
TILE = 0.25                             # повторений текстуры травы на метр (как у прежней земли)
# Поворот рельефа вокруг вертикальной оси: (x, z) исходного ландшафта -> (z, -x) в сцене.
# Овраг, который был справа от входа (+x), оказывается с противоположной от дороги стороны (-z), у стены казармы.
ROTATE = True

# ---------------------------------------------------------------- чтение
V = []; F = []
for line in open(SRC, encoding='utf-8', errors='ignore'):
    w = line.split()
    if not w: continue
    if w[0] == 'v': V.append([float(x) for x in w[1:4]])
    elif w[0] == 'f': F.append([int(t.split('/')[0]) - 1 for t in w[1:4]])
V = np.array(V); F = np.array(F)

# вершины в OBJ дублируются по подобъектам: склеиваем одинаковые
uniq = {}; remap = []
for v in V:
    k = tuple(np.round(v, 3))
    if k not in uniq: uniq[k] = len(uniq)
    remap.append(uniq[k])
remap = np.array(remap)
U = np.zeros((len(uniq), 3))
for k, i in uniq.items(): U[i] = k
F = remap[F]

# ---------------------------------------------------------------- контуры дыр
directed = {}
cnt = collections.Counter()
for t in F:
    for a, b in ((t[0], t[1]), (t[1], t[2]), (t[2], t[0])): cnt[(a, b)] += 1
for (a, b) in cnt:
    if (b, a) not in cnt: directed[a] = b
seen = set(); loops = []
for s in directed:
    if s in seen: continue
    L = [s]; seen.add(s); x = directed[s]
    while x != s and x in directed and x not in seen:
        L.append(x); seen.add(x); x = directed[x]
    loops.append(L)
def area(P):
    return 0.5 * sum(P[i, 0] * P[(i + 1) % len(P), 1] - P[(i + 1) % len(P), 0] * P[i, 1] for i in range(len(P)))
holes = []
for L in loops:
    P = U[L][:, [0, 2]]
    if area(P) > 0:                      # внешний контур имеет обратное направление обхода
        holes.append(Path(P))
print('дыр найдено:', len(holes))

# ---------------------------------------------------------------- выборка высот на новой сетке
n = int(2 * HALF / STEP) + 1
xs = np.linspace(-HALF, HALF, n)          # координаты сцены
X, Z = np.meshgrid(xs, xs, indexing='ij')  # X[i,j], Z[i,j]
tri = Triangulation(U[:, 0], U[:, 2], F)
interp = LinearTriInterpolator(tri, U[:, 1])
# точка сцены (X, Z) берется из исходного ландшафта в точке SX, SZ (с учетом поворота)
if ROTATE:
    SX = ORIGIN_X - Z
    SZ = ORIGIN_Z + X
else:
    SX = ORIGIN_X + X
    SZ = ORIGIN_Z + Z
H = interp(SX, SZ)
H = np.ma.filled(H, np.nan)

pts = np.column_stack([SX.ravel(), SZ.ravel()])
hole_mask = np.zeros(X.shape, bool)
for p in holes:
    hole_mask |= p.contains_points(pts).reshape(X.shape)
H[hole_mask] = GROUND                      # дыры заделаны плоскостью
print('узлов в дырах:', int(hole_mask.sum()))

# продолжение рельефа за границы исходного ландшафта: ближайшая высота, затухающая до уровня плато
outside = np.isnan(H)
dist, (ii, jj) = ndimage.distance_transform_edt(outside, return_indices=True)
near = H[ii, jj]
H = np.where(outside, GROUND + (near - GROUND) * np.exp(-dist * STEP / 30.0), H)

# легкое сглаживание граней грубой сетки; продолженная часть сглаживается сильнее (без "лучей" от ближайших узлов)
H_near = ndimage.gaussian_filter(H, sigma=0.8, mode='nearest')
H_far = ndimage.gaussian_filter(H, sigma=6.0, mode='nearest')
m = ndimage.gaussian_filter((~outside).astype(float), sigma=2.0, mode='nearest')
H = m * H_near + (1 - m) * H_far
H[hole_mask] = GROUND                      # дыры снова строго плоские

# ---------------------------------------------------------------- ровная территория сцены
x0, x1, z0, z1 = FLAT
dx = np.maximum(np.maximum(x0 - X, X - x1), 0)
dz = np.maximum(np.maximum(z0 - Z, Z - z1), 0)
d = np.hypot(dx, dz)
t = np.clip(1.0 - d / BLEND, 0, 1)
w = t * t * (3 - 2 * t)                    # smoothstep: 1 внутри территории, 0 за переходом
H = GROUND + (H - GROUND) * (1 - w)
Y = H - GROUND                             # плато -> y = 0

# ---------------------------------------------------------------- нормали и запись
gx, gz = np.gradient(Y, STEP, STEP)
N = np.stack([-gx, np.ones_like(Y), -gz], axis=-1)
N /= np.linalg.norm(N, axis=-1, keepdims=True)

def idx(i, j): return i * n + j + 1        # индексы OBJ с единицы
with open(DST, 'w', encoding='utf-8', newline='\n') as f:
    f.write('# Ландшафт для сцены "Зона": %d x %d узлов, шаг %.1f м\n' % (n, n, STEP))
    f.write('# получен скриптом tools/make_landscape.py из игрового ландшафта (дыры заделаны, территория выровнена)\n')
    for i in range(n):
        for j in range(n):
            f.write('v %.3f %.3f %.3f\n' % (X[i, j], Y[i, j], Z[i, j]))
    for i in range(n):
        for j in range(n):
            f.write('vt %.4f %.4f\n' % (X[i, j] * TILE, Z[i, j] * TILE))
    for i in range(n):
        for j in range(n):
            f.write('vn %.4f %.4f %.4f\n' % tuple(N[i, j]))
    # ландшафт состоит из 5 подобъектов: центр (территория сцены и ее окрестности)
    # и четыре сектора вокруг него; вершины общие, поэтому швов между подобъектами нет
    parts = collections.OrderedDict((k, []) for k in
        ('landscape_center', 'landscape_front', 'landscape_back', 'landscape_left', 'landscape_right'))
    CENTER = 48.0
    for i in range(n - 1):
        for j in range(n - 1):
            cx = 0.5 * (X[i, j] + X[i + 1, j])
            cz = 0.5 * (Z[i, j] + Z[i, j + 1])
            if abs(cx) <= CENTER and abs(cz) <= CENTER: name = 'landscape_center'
            elif abs(cz) >= abs(cx): name = 'landscape_front' if cz > 0 else 'landscape_back'
            else: name = 'landscape_right' if cx > 0 else 'landscape_left'
            a = idx(i, j); b = idx(i, j + 1); c = idx(i + 1, j); e = idx(i + 1, j + 1)
            # обход против часовой стрелки при взгляде сверху (нормаль вверх)
            parts[name].append('f %d/%d/%d %d/%d/%d %d/%d/%d\n' % (a, a, a, b, b, b, c, c, c))
            parts[name].append('f %d/%d/%d %d/%d/%d %d/%d/%d\n' % (c, c, c, b, b, b, e, e, e))
    for name, lines in parts.items():
        f.write('o %s\n' % name)
        f.write('s 1\n')
        f.writelines(lines)
        print(name, len(lines), 'треугольников')
print('записано', DST, 'высоты: %.2f .. %.2f' % (Y.min(), Y.max()))
np.save('terrain_Y.npy', Y)

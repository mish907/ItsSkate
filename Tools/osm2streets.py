"""Turns the OpenStreetMap extracts of the World Streets map's places into one C# data file.

    python -I Tools/osm2streets.py Assets/Game/Scripts/World/Real/StreetsData.cs [preview_dir]

Each place (PLACES below) is cut from its own extract (Tools/osm/<file>.osm, downloaded from the OSM API's
/api/0.6/map?bbox=...) around its own origin: x runs east and z north, in metres. Out of each come the buildings (outline,
height, height of the underside, and whether it is old stone), the paved squares, the lawns and planting beds, water,
the streets with their widths, the trees, and a few named shapes the map's builder places the spot's own obstacles on
(a monument's footprint, a fountain, a park's outline).

Building parts (building:part) stand in for their building when they cover 85% of it; otherwise the outline stays and
only parts taller than it go on top. Heights: OSM's height, else storeys x the place's storey height + its ground floor,
else the place's usual number of storeys (one for kiosks, sheds and anything under 60 m2). Anything underground, below
ground level or inside a tunnel is left out.

The data is (c) OpenStreetMap contributors, under the ODbL (https://www.openstreetmap.org/copyright).
"""
import json
import math
import os
import sys
import xml.etree.ElementTree as ET

PLACES = [
    # Place de la République, Paris: the square as rebuilt in 2013, around the Monument à la République.
    dict(cls='Republique', osm='republique.osm', origin=('way', '227150549'), half=(150.0, 105.0),
         floor=3.2, ground=1.6, levels=6, stone_all=True, paved_parks=False,
         shapes={'Square': '450130138', 'Monument': '227150549', 'Mirror': '313420244', 'Steps': '227150545'}),
    # Dizengoff Square, Tel Aviv: back at street level since 2018, the Fire and Water fountain in the middle.
    dict(cls='Dizengoff', osm='dizengoff.osm', origin=('way', '1019049226'), half=(85.0, 85.0),
         floor=3.0, ground=1.0, levels=4, stone_all=False, paved_parks=False,
         shapes={'Fountain': '1019049226', 'Path': '1019049252'}),
    # Sankaku Koen (Mitsu Park), Amerikamura, Osaka.
    dict(cls='Triangle', osm='triangle.osm', origin=('way', '264998665'), half=(70.0, 65.0),
         floor=3.3, ground=1.2, levels=5, stone_all=False, paved_parks=True,
         shapes={'Park': '264998665'}),
    # Freedom Plaza ("Pulaski"), Washington DC: the raised plaza with Robert Venturi's inlay of L'Enfant's plan.
    dict(cls='Pulaski', osm='pulaski.osm', origin=('way', '899927468'), half=(130.0, 70.0),
         floor=3.8, ground=1.5, levels=9, stone_all=True, paved_parks=True,
         shapes={'Plaza': '899927467', 'Platform': '899927468', 'Plan': '899927546', 'FountainSurround': '899927466',
                 'Fountain': '899927458', 'Statue': '899927527', 'StatueGarden': '899927528'},
         inlay='Plan'),
    # The Undercroft, Southbank Centre, London: the covered skate space under the Queen Elizabeth Hall.
    dict(cls='Southbank', osm='southbank.osm', origin=('way', '246278864'), half=(100.0, 80.0),
         floor=3.4, ground=1.2, levels=5, stone_all=False, paved_parks=False,
         shapes={'Undercroft': '246278864', 'Hall': '25913652'}),
    # The Brooklyn Banks, New York: the brick banks under the Manhattan approach and ramps of the Brooklyn Bridge.
    dict(cls='Brooklyn', osm='brooklyn.osm', origin=(40.7114732, -74.0029473), half=(100.0, 90.0),
         floor=3.5, ground=1.5, levels=8, stone_all=False, paved_parks=False,
         shapes={'Loop': '410301163', 'Strip': '890862757'}),
    # The Kulturforum, Berlin: the Piazzetta, the granite plaza sloping up from Matthäikirchplatz to the museums' foyer.
    # It is mapped as building parts (the slope, the terrace beside it, the flat forecourt at its top) over the car park
    # under it; the map's builder makes them a slope and two levels instead.
    dict(cls='Kulturforum', osm='kulturforum.osm', origin=('way', '305204106'), half=(105.0, 90.0),
         floor=3.6, ground=1.5, levels=5, stone_all=False, paved_parks=False, drop=['305204106', '143367746', '26444282', '305204162', '305204112', '1334597070', '1335072491'],
         shapes={'Piazzetta': '305204106', 'Edge': '305204162', 'Forecourt': '305204112'}),
    # "Stalin", Letná, Prague: the granite plaza where Stalin's monument stood (1955-1962), the Metronome on its plinth.
    # The plaza is a multipolygon: Plaza is its outline, Plaza_1, Plaza_2 ... the planters and benches cut out of it.
    dict(cls='Letna', osm='letna.osm', origin=('r', '12273886'), half=(110.0, 75.0),
         floor=3.2, ground=1.2, levels=4, stone_all=False, paved_parks=False,
         drop=['455283557', '903723917', '905787066'],   # the plinth (built in granite) and two old metal stubs on it
         shapes={'Plaza': 'r12273886', 'Metronome': '455283559'}),
    # Plaza de la República, Mexico City, round the Monumento a la Revolución. The monument's outline is dropped (it
    # would be one solid block); the builder raises its four piers and arches, and the mapped dome parts stay on top.
    dict(cls='Revolucion', osm='revolucion.osm', origin=('way', '158032450'), half=(140.0, 85.0),
         floor=3.4, ground=1.5, levels=4, stone_all=False, paved_parks=False, drop=['158032450'],
         shapes={'Monument': '158032450', 'Plaza': 'r7841259'}),
]

SMALL = {'toilets', 'kiosk', 'shed', 'hut', 'garage', 'garages', 'roof', 'service', 'cabin', 'container'}
STONE_KINDS = {'church', 'cathedral', 'chapel', 'government', 'civic', 'public', 'museum', 'theatre'}
WIDTHS = {'motorway': 14.0, 'trunk': 14.0, 'primary': 12.0, 'secondary': 10.0, 'tertiary': 8.0, 'unclassified': 7.0,
          'residential': 6.5, 'living_street': 5.5, 'service': 4.5,
          'motorway_link': 7.0, 'trunk_link': 7.0, 'primary_link': 6.5, 'secondary_link': 6.0, 'tertiary_link': 6.0}


def load(path, origin):
    root = ET.parse(path).getroot()
    raw = {n.get('id'): (float(n.get('lat')), float(n.get('lon'))) for n in root.iter('node')}
    ways = {}
    for w in root.iter('way'):
        ways[w.get('id')] = ({t.get('k'): t.get('v') for t in w.iter('tag')}, [nd.get('ref') for nd in w.iter('nd')])
    if origin[0] in ('way', 'r'):
        if origin[0] == 'way':
            refs = ways[origin[1]][1]
        else:
            rel = next(r for r in root.iter('relation') if r.get('id') == origin[1])
            refs = [n for m in rel.iter('member') if m.get('type') == 'way' and m.get('role') == 'outer'
                    and m.get('ref') in ways for n in ways[m.get('ref')][1]]
        pts = [raw[r] for r in refs if r in raw]
        lat0 = (min(p[0] for p in pts) + max(p[0] for p in pts)) / 2
        lon0 = (min(p[1] for p in pts) + max(p[1] for p in pts)) / 2
    else:
        lat0, lon0 = origin
    kx = 111320.0 * math.cos(math.radians(lat0))
    kz = 110574.0
    nodes = {k: ((lon - lon0) * kx, (lat - lat0) * kz) for k, (lat, lon) in raw.items()}
    ways = {k: (t, [nodes[r] for r in refs if r in nodes]) for k, (t, refs) in ways.items()}
    rels = []
    for r in root.iter('relation'):
        rels.append((r.get('id'), {t.get('k'): t.get('v') for t in r.iter('tag')},
                     [(m.get('type'), m.get('ref'), m.get('role')) for m in r.iter('member')]))
    trees = []
    for n in root.iter('node'):
        tags = {t.get('k'): t.get('v') for t in n.iter('tag')}
        if tags.get('natural') == 'tree':
            trees.append(nodes[n.get('id')])
    return ways, rels, trees, (lat0, lon0)


def area(p):
    return 0.5 * sum(p[i][0] * p[(i + 1) % len(p)][1] - p[(i + 1) % len(p)][0] * p[i][1] for i in range(len(p)))


def ring(pts):
    """A closed way as a ring without the repeated last point, counter-clockwise seen from above."""
    if len(pts) > 1 and pts[0] == pts[-1]:
        pts = pts[:-1]
    out = []
    for p in pts:
        if not out or math.dist(p, out[-1]) > 0.05:
            out.append(p)
    if len(out) > 2 and math.dist(out[0], out[-1]) <= 0.05:
        out.pop()
    if len(out) > 2 and area(out) < 0:
        out.reverse()
    return out


def join(rel_members, ways, role='outer'):
    """A multipolygon's rings of one role, joining the ways end to end."""
    segs = [list(ways[ref][1]) for typ, ref, r in rel_members if typ == 'way' and r == role and ref in ways and ways[ref][1]]
    rings = []
    while segs:
        cur = segs.pop(0)
        changed = True
        while changed and cur[0] != cur[-1]:
            changed = False
            for s in segs:
                if s[0] == cur[-1]:
                    cur += s[1:]
                elif s[-1] == cur[-1]:
                    cur += s[::-1][1:]
                elif s[-1] == cur[0]:
                    cur = s[:-1] + cur
                elif s[0] == cur[0]:
                    cur = s[::-1][:-1] + cur
                else:
                    continue
                segs.remove(s)
                changed = True
                break
        if len(cur) >= 4 and cur[0] == cur[-1]:
            rings.append(ring(cur))
    return rings


def centroid(p):
    return (sum(q[0] for q in p) / len(p), sum(q[1] for q in p) / len(p))


def inside(pt, poly):
    x, z = pt
    c = False
    for i in range(len(poly)):
        x1, z1 = poly[i]
        x2, z2 = poly[(i + 1) % len(poly)]
        if (z1 > z) != (z2 > z) and x < (x2 - x1) * (z - z1) / (z2 - z1) + x1:
            c = not c
    return c


def clip(p, hx, hz):
    """The polygon cut to the box |x| <= hx, |z| <= hz (Sutherland-Hodgman), counter-clockwise; [] if nothing is left."""
    for axis, lim, sign in ((0, hx, 1), (0, hx, -1), (1, hz, 1), (1, hz, -1)):
        if not p:
            return []
        out = []
        for i in range(len(p)):
            a, b = p[i - 1], p[i]
            ina, inb = sign * a[axis] <= lim, sign * b[axis] <= lim
            if ina != inb:
                t = (sign * lim - a[axis]) / (b[axis] - a[axis])
                out.append((a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t))
            if inb:
                out.append(b)
        p = out
    return ring(p) if len(p) >= 3 else []


def num(v):
    try:
        return float(str(v).split()[0].replace(',', '.'))
    except (ValueError, IndexError):
        return None


def below_ground(tags):
    lay = num(tags.get('layer', '0')) or 0
    lev = tags.get('level', '')
    return (tags.get('location') == 'underground' or tags.get('tunnel') not in (None, 'no') or lay < 0
            or tags.get('indoor') not in (None, 'no') or lev.startswith('-') or ';-' in lev)


def convert(pl):
    ways, rels, trees, origin = load(os.path.join('Tools', 'osm', pl['osm']), pl['origin'])
    hx, hz = pl['half']

    def in_box(p, m=0.0):
        cx, cz = centroid(p)
        return abs(cx) < hx + m and abs(cz) < hz + m

    def cut(p):
        q = clip(p, hx, hz)
        return q if len(q) >= 3 and abs(area(q)) >= 4 else None

    def height_of(tags, footprint=None):
        h = num(tags.get('height')) if 'height' in tags else None
        if h:
            return h
        lv = num(tags.get('building:levels')) if 'building:levels' in tags else None
        small = tags.get('building') in SMALL or (footprint is not None and abs(area(footprint)) < 60)
        n = lv if lv else (1.0 if small else pl['levels'])
        return n * pl['floor'] + pl['ground']

    def min_height_of(tags):
        if 'min_height' in tags and num(tags['min_height']) is not None:
            return num(tags['min_height'])
        if 'building:min_level' in tags and num(tags['building:min_level']) is not None:
            return num(tags['building:min_level']) * pl['floor'] + pl['ground']
        return 0.0

    outlines, parts = [], []
    drop = set(pl.get('drop', []))
    for wid, (tags, pts) in ways.items():
        if len(pts) < 4 or pts[0] != pts[-1] or below_ground(tags) or wid in drop:
            continue
        if tags.get('building:part') and tags['building:part'] not in ('roof', 'verticalpassage'):
            parts.append((wid, tags, ring(pts)))
        elif tags.get('building') and tags['building'] not in ('roof', 'no', 'construction') and not tags.get('building:part'):
            outlines.append((wid, tags, ring(pts)))
    for rid, tags, members in rels:
        if tags.get('type') == 'multipolygon' and tags.get('building') and not below_ground(tags):
            for p in join(members, ways):
                outlines.append((rid, tags, p))

    def stone(wid, tags):
        return pl['stone_all'] or tags.get('historic') or tags.get('heritage') or tags.get('building') in STONE_KINDS

    buildings = []
    own, loose = {}, []
    for wid, tags, p in parts:
        if len(p) < 3 or cut(p) is None:
            continue
        owner = next((o for o in outlines if inside(centroid(p), o[2])), None)
        if owner:
            own.setdefault(owner[0], []).append((wid, tags, p))
        else:
            loose.append((wid, tags, p))
    for wid, tags, p in outlines:
        if len(p) < 3 or cut(p) is None:
            continue
        kind = 2 if stone(wid, tags) else 0
        mine = own.get(wid, [])
        covered = sum(abs(area(q)) for _, _, q in mine) / abs(area(p))
        if mine and covered >= 0.85:
            for pw, pt, q in mine:
                buildings.append((kind, height_of(pt, q), min_height_of(pt), q, pw))
            continue
        h = height_of(tags, p) if 'building:levels' in tags or 'height' in tags or not mine else max(height_of(t) for _, t, _ in mine)
        buildings.append((kind, h, min_height_of(tags), p, wid))
        for pw, pt, q in mine:
            if height_of(pt) > h + 0.5:
                buildings.append((kind, height_of(pt), h, q, pw))
    for pw, pt, q in loose:
        buildings.append((2 if stone(pw, pt) else 0, height_of(pt, q), min_height_of(pt), q, pw))
    buildings = [(k, h, mh, cut(p), w) for k, h, mh, p, w in buildings if cut(p) is not None and h > mh + 0.5]

    def is_square(tags):
        return (tags.get('area:highway') == 'pedestrian' or (tags.get('highway') == 'pedestrian' and tags.get('area') == 'yes')
                or tags.get('place') == 'square' or tags.get('man_made') == 'courtyard'
                or (pl['paved_parks'] and tags.get('leisure') == 'park'))

    def is_green(tags):
        return (tags.get('landuse') in ('grass', 'flowerbed', 'meadow', 'village_green') or tags.get('leisure') == 'garden'
                or tags.get('natural') in ('grassland', 'scrub') or tags.get('man_made') == 'planter')

    def is_water(tags):
        return tags.get('natural') == 'water' or tags.get('amenity') == 'fountain'

    squares, green, water = [], [], []
    for wid, (tags, pts) in ways.items():
        if len(pts) < 4 or pts[0] != pts[-1] or below_ground(tags) or cut(ring(pts)) is None:
            continue
        for test, out in ((is_water, water), (is_green, green), (is_square, squares)):
            if test(tags):
                out.append((wid, cut(ring(pts))))
                break
    for rid, tags, members in rels:
        if tags.get('type') != 'multipolygon' or below_ground(tags):
            continue
        for test, out in ((is_water, water), (is_green, green), (is_square, squares)):
            if test(tags):
                for p in join(members, ways):
                    if cut(p) is not None:
                        out.append((rid, cut(p)))
                break

    streets, decks = [], []
    for wid, (tags, pts) in ways.items():
        h = tags.get('highway')
        if h in WIDTHS and tags.get('area') != 'yes' and not below_ground(tags) and len(pts) > 1:
            if any(abs(x) < hx + 20 and abs(z) < hz + 20 for x, z in pts):
                lay = num(tags.get('layer', '0')) or 0
                if tags.get('bridge') not in (None, 'no') and lay >= 1:
                    # a road in the air: its deck goes over whatever is under it
                    lanes = num(tags.get('lanes')) if 'lanes' in tags else None
                    decks.append((lay, min(18.0, lanes * 3.4 + 1.0) if lanes else 7.0, pts))
                    continue
                w = num(tags.get('width')) if 'width' in tags else None
                if not w:
                    lanes = num(tags.get('lanes')) if 'lanes' in tags else None
                    w = min(18.0, lanes * 3.1 + 0.6) if lanes else WIDTHS[h]
                    if tags.get('oneway') == 'yes' and not lanes:
                        w = min(w, 6.0)
                streets.append((tags.get('name', ''), w, pts))

    trees = [t for t in trees if abs(t[0]) < hx and abs(t[1]) < hz]
    for wid, (tags, pts) in ways.items():
        if tags.get('natural') == 'tree_row' and len(pts) >= 2:
            for i in range(len(pts) - 1):
                a, b = pts[i], pts[i + 1]
                n = max(1, int(math.dist(a, b) / 7.0))
                for k in range(n + 1):
                    t = (a[0] + (b[0] - a[0]) * k / n, a[1] + (b[1] - a[1]) * k / n)
                    if abs(t[0]) < hx and abs(t[1]) < hz:
                        trees.append(t)

    shapes = {}
    for name, wid in pl['shapes'].items():
        if wid.startswith('r'):
            # a multipolygon: its outline, then its holes as name_1, name_2, ...
            members = next(m for rid, t, m in rels if rid == wid[1:])
            shapes[name] = max(join(members, ways), key=lambda q: abs(area(q)))
            for k, q in enumerate(join(members, ways, 'inner')):
                shapes[f'{name}_{k + 1}'] = q
            continue
        tags, pts = ways[wid]
        shapes[name] = ring(pts) if pts[0] == pts[-1] else list(pts)

    # lines drawn into a paving (the streets of L'Enfant's plan inlaid in Freedom Plaza): paths wholly inside that shape
    lines = []
    if pl.get('inlay'):
        frame = shapes[pl['inlay']]
        for wid, (tags, pts) in ways.items():
            if tags.get('highway') in ('path', 'footway') and len(pts) > 1 and all(inside(q, frame) for q in pts):
                lines.append(pts)

    print(f"{pl['cls']}: origin {origin[0]:.6f}, {origin[1]:.6f}; {len(buildings)} buildings, {len(squares)} squares, "
          f"{len(green)} green, {len(water)} water, {len(streets)} streets, {len(decks)} decks, {len(trees)} trees")
    return dict(origin=origin, buildings=buildings, squares=squares, green=green, water=water, streets=streets,
                decks=decks, trees=trees, shapes=shapes, lines=lines)


def f(v):
    s = f"{v:.2f}".rstrip('0').rstrip('.')
    return (s if s not in ('-0', '') else '0') + 'f'


def flat(p):
    return ', '.join(f"{f(x)}, {f(z)}" for x, z in p)


def write_cs(path, data):
    L = ['// Made by Tools/osm2streets.py from OpenStreetMap data, (c) OpenStreetMap contributors, ODbL',
         '// (https://www.openstreetmap.org/copyright). Do not edit: change the script and run it again.',
         'using System.Collections.Generic;', '', 'namespace FlickCity', '{',
         '    /// <summary>A real place from OpenStreetMap, in metres: x east, z north. Rings run counter-clockwise seen',
         '    /// from above.</summary>',
         '    public sealed class RealPlace',
         '    {',
         '        /// <summary>Where the origin is, latitude and longitude.</summary>',
         '        public double Lat, Lon;',
         '        /// <summary>Half the width (east-west) and depth (north-south) the place was cut to.</summary>',
         '        public float HalfX, HalfZ;',
         '        /// <summary>Kind (0 plastered or modern, 2 stone), height, height of its underside, then x, z pairs.</summary>',
         '        public float[][] Buildings;',
         '        /// <summary>Paved squares and walks, lawns and planting beds, water (x, z pairs).</summary>',
         '        public float[][] Squares, Green, Water;',
         '        /// <summary>Streets: width, then the centre line as x, z pairs.</summary>',
         '        public float[][] Streets;',
         '        /// <summary>Trees (x, z pairs).</summary>',
         '        public float[] Trees;',
         '        /// <summary>Roads on bridges and ramps: OSM layer (1 is the lowest), width, then the centre line (x, z).</summary>',
         '        public float[][] Decks = new float[0][];',
         '        /// <summary>Lines drawn into a paving, such as an inlaid map (x, z pairs).</summary>',
         '        public float[][] Lines = new float[0][];',
         '        /// <summary>Named outlines the spot\'s obstacles are placed on (x, z pairs).</summary>',
         '        public Dictionary<string, float[]> Shapes;',
         '    }', '',
         '    public static class StreetsData',
         '    {']
    for pl in PLACES:
        d = data[pl['cls']]
        L.append(f"        public static readonly RealPlace {pl['cls']} = new RealPlace")
        L.append('        {')
        L.append(f"            Lat = {d['origin'][0]:.7f}, Lon = {d['origin'][1]:.7f}, HalfX = {f(pl['half'][0])}, HalfZ = {f(pl['half'][1])},")
        L.append('            Buildings = new float[][]')
        L.append('            {')
        for kind, h, mh, p, wid in sorted(d['buildings'], key=lambda b: b[4]):
            L.append(f"                new float[] {{ {kind}, {f(h)}, {f(mh)}, {flat(p)} }},")
        L.append('            },')
        for key in ('squares', 'green', 'water'):
            L.append(f'            {key.capitalize()} = new float[][]')
            L.append('            {')
            for wid, p in d[key]:
                if len(p) >= 3:
                    L.append(f"                new float[] {{ {flat(p)} }},")
            L.append('            },')
        L.append('            Streets = new float[][]')
        L.append('            {')
        for name, w, p in d['streets']:
            L.append(f"                new float[] {{ {f(w)}, {flat(p)} }},")
        L.append('            },')
        L.append(f"            Trees = new float[] {{ {flat(d['trees'])} }},")
        if d['decks']:
            L.append('            Decks = new float[][]')
            L.append('            {')
            for lay, w, p in d['decks']:
                L.append(f"                new float[] {{ {f(lay)}, {f(w)}, {flat(p)} }},")
            L.append('            },')
        if d['lines']:
            L.append('            Lines = new float[][]')
            L.append('            {')
            for p in d['lines']:
                L.append(f"                new float[] {{ {flat(p)} }},")
            L.append('            },')
        L.append('            Shapes = new Dictionary<string, float[]>')
        L.append('            {')
        for name, p in d['shapes'].items():
            L.append(f'                ["{name}"] = new float[] {{ {flat(p)} }},')
        L.append('            },')
        L.append('        };')
        L.append('')
    L[-1] = '    }'
    L.append('}')
    with open(path, 'w', encoding='utf-8', newline='\n') as fh:
        fh.write('\n'.join(L) + '\n')


def write_preview(folder, pl, d):
    """Shapes for a top-down picture: squares, green, water, streets, buildings, named shapes, trees."""
    items = [{'t': 'poly', 'c': [180, 180, 175], 'p': [c for q in p for c in q]} for _, p in d['squares']]
    items += [{'t': 'poly', 'c': [90, 150, 70], 'p': [c for q in p for c in q]} for _, p in d['green']]
    items += [{'t': 'poly', 'c': [70, 120, 180], 'p': [c for q in p for c in q]} for _, p in d['water']]
    items += [{'t': 'line', 'c': [35, 35, 38], 'w': w, 'p': [c for q in p for c in q]} for _, w, p in d['streets']]
    for kind, h, mh, p, wid in d['buildings']:
        g = int(min(235, 80 + h * 3))
        items.append({'t': 'poly', 'c': [g, g - 25, g - 55] if kind == 2 else [g, g, g], 'p': [c for q in p for c in q]})
    for name, p in d['shapes'].items():
        items.append({'t': 'outline', 'c': [255, 40, 40], 'p': [c for q in p for c in q]})
    items += [{'t': 'dot', 'c': [20, 110, 20], 'p': list(t)} for t in d['trees']]
    hx, hz = pl['half']
    with open(os.path.join(folder, pl['cls'] + '.json'), 'w') as fh:
        json.dump({'view': [-hx - 10, hx + 10, -hz - 10, hz + 10, 3.0], 'items': items}, fh)


def main(out_cs, preview=None):
    data = {pl['cls']: convert(pl) for pl in PLACES}
    write_cs(out_cs, data)
    if preview:
        for pl in PLACES:
            write_preview(preview, pl, data[pl['cls']])


if __name__ == '__main__':
    main(sys.argv[1], sys.argv[2] if len(sys.argv) > 2 else None)

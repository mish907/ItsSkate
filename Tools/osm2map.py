"""Turns an OpenStreetMap extract into a C# data file for a real-place map, and an SVG picture of it to check.

    python -I Tools/osm2map.py Tools/osm/macba.osm Assets/Game/Scripts/World/Real/MacbaData.cs [preview.json]

The map's origin is the middle of MACBA's forecourt (ORIGIN below); x runs east and z north, in metres. What goes out:
buildings (their outline, how high they go and what kind they are), the paved squares, the streets with their widths,
and trees. Building parts (building:part) are used where a building has them, so the skyline steps the way the real one
does, and the outline is dropped then so walls don't sit on top of each other.

The data is (c) OpenStreetMap contributors, under the ODbL (https://www.openstreetmap.org/copyright).
"""
import math
import sys
import xml.etree.ElementTree as ET

ORIGIN = (41.3830, 2.16704)   # lat, lon: the middle of MACBA's forecourt, in front of the long ledge
HALF_X, HALF_Z = 150.0, 140.0  # keep what is inside this box
MUSEUM = '36930946'
# Old stone buildings: the Convent dels Angels (FAD), the Casa de la Misericordia chapel, Santa Maria de Montalegre,
# the Col.legi de Sant Guillem, the CCCB theatre (the old Casa de la Caritat).
STONE = {'216980012', '951592719', '216981044', '338758944', '777737073', '777737022', '777955937', '305246059'}
FLOOR = 3.3      # a storey in the Raval's old blocks
GROUND = 1.2     # the ground floor is taller than the rest by this much


def load(path):
    root = ET.parse(path).getroot()
    lat0, lon0 = ORIGIN
    kx = 111320.0 * math.cos(math.radians(lat0))
    kz = 110574.0
    nodes = {}
    for n in root.iter('node'):
        nodes[n.get('id')] = ((float(n.get('lon')) - lon0) * kx, (float(n.get('lat')) - lat0) * kz)
    ways = {}
    for w in root.iter('way'):
        tags = {t.get('k'): t.get('v') for t in w.iter('tag')}
        pts = [nodes[nd.get('ref')] for nd in w.iter('nd') if nd.get('ref') in nodes]
        ways[w.get('id')] = (tags, pts)
    rels = []
    for r in root.iter('relation'):
        tags = {t.get('k'): t.get('v') for t in r.iter('tag')}
        members = [(m.get('type'), m.get('ref'), m.get('role')) for m in r.iter('member')]
        rels.append((r.get('id'), tags, members))
    trees = []
    for n in root.iter('node'):
        tags = {t.get('k'): t.get('v') for t in n.iter('tag')}
        if tags.get('natural') == 'tree':
            trees.append(nodes[n.get('id')])
    return ways, rels, trees


def area(p):
    return 0.5 * sum(p[i][0] * p[(i + 1) % len(p)][1] - p[(i + 1) % len(p)][0] * p[i][1] for i in range(len(p)))


def ring(pts):
    """A closed way as a ring without the repeated last point, counter-clockwise seen from above (x east, z north)."""
    if len(pts) > 1 and pts[0] == pts[-1]:
        pts = pts[:-1]
    # drop points closer than 5 cm to the last one kept
    out = []
    for p in pts:
        if not out or math.dist(p, out[-1]) > 0.05:
            out.append(p)
    if len(out) > 2 and math.dist(out[0], out[-1]) <= 0.05:
        out.pop()
    if area(out) < 0:
        out.reverse()
    return out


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


def in_box(p):
    cx, cz = centroid(p)
    return abs(cx) < HALF_X and abs(cz) < HALF_Z


SMALL = {'toilets', 'kiosk', 'shed', 'hut', 'garage', 'garages', 'roof', 'service', 'cabin', 'container'}


def height_of(tags, footprint=None):
    """Its height in metres: OpenStreetMap's height, else its storeys; a kiosk, a shed or a small hut without either
    is one storey, anything else five (the Raval's usual)."""
    if 'height' in tags:
        try:
            return float(tags['height'].split()[0])
        except ValueError:
            pass
    levels = tags.get('building:levels')
    small = tags.get('building') in SMALL or (footprint is not None and abs(area(footprint)) < 60)
    try:
        n = float(levels) if levels else (1.0 if small else 5.0)
    except ValueError:
        n = 5.0
    return n * FLOOR + GROUND


def min_height_of(tags):
    if 'min_height' in tags:
        try:
            return float(tags['min_height'].split()[0])
        except ValueError:
            pass
    if 'building:min_level' in tags:
        try:
            return float(tags['building:min_level']) * FLOOR + GROUND
        except ValueError:
            pass
    return 0.0


def main(osm, out_cs, out_svg):
    ways, rels, trees = load(osm)

    outlines, parts = [], []
    for wid, (tags, pts) in ways.items():
        if len(pts) < 4 or pts[0] != pts[-1]:
            continue
        if tags.get('building:part') and tags['building:part'] != 'roof':
            parts.append((wid, tags, ring(pts)))
        elif tags.get('building') and tags['building'] not in ('roof', 'no'):
            outlines.append((wid, tags, ring(pts)))
    for rid, tags, members in rels:
        if tags.get('type') == 'multipolygon' and tags.get('building'):
            for typ, ref, role in members:
                if typ == 'way' and role == 'outer' and ref in ways and len(ways[ref][1]) >= 4:
                    outlines.append((rid, tags, ring(ways[ref][1])))

    museum = next(o for o in outlines if o[0] == MUSEUM)
    buildings = []   # (kind, height, minHeight, ring, id)
    museum_parts = []
    own = {}         # outline id -> its parts
    loose = []
    for wid, tags, p in parts:
        if not in_box(p) or abs(area(p)) < 4:
            continue
        if inside(centroid(p), museum[2]):
            museum_parts.append((height_of(tags), p, wid))
            continue
        owner = next((o for o in outlines if o[0] != MUSEUM and inside(centroid(p), o[2])), None)
        if owner:
            own.setdefault(owner[0], []).append((wid, tags, p))
        else:
            loose.append((wid, tags, p, None))
    for wid, tags, p in outlines:
        if wid == MUSEUM or not in_box(p) or abs(area(p)) < 4:
            continue
        kind = 2 if wid in STONE or tags.get('historic') else 0
        mine = own.get(wid, [])
        covered = sum(abs(area(q)) for _, _, q in mine) / abs(area(p))
        if mine and covered >= 0.85:
            # the parts make up the whole building: they stand in for it
            for pw, pt, q in mine:
                k = 2 if pw in STONE or kind == 2 else 0
                buildings.append((k, height_of(pt), min_height_of(pt), q, pw))
            continue
        h = height_of(tags, p) if 'building:levels' in tags or 'height' in tags or not mine else max(height_of(t) for _, t, _ in mine)
        buildings.append((kind, h, min_height_of(tags), p, wid))
        # a part that rises above the outline (a tower, a stair house) goes on top of it; lower ones are inside it
        for pw, pt, q in mine:
            if height_of(pt) > h + 0.5:
                buildings.append((kind, height_of(pt), h, q, pw))
    for pw, pt, q, _ in loose:
        buildings.append((2 if pw in STONE else 0, height_of(pt, q), min_height_of(pt), q, pw))

    squares = []
    for wid, (tags, pts) in ways.items():
        if len(pts) >= 4 and pts[0] == pts[-1] and in_box(pts) and (
                tags.get('area:highway') == 'pedestrian' or (tags.get('highway') == 'pedestrian' and tags.get('area') == 'yes')
                or tags.get('place') == 'square' or tags.get('leisure') in ('pitch', 'playground', 'garden') or tags.get('man_made') == 'courtyard'
                # the museum's extension works fenced off the square's east side in 2025: it is still the square here
                or (tags.get('landuse') == 'construction' and 'MACBA' in tags.get('name', ''))):
            squares.append((tags.get('name', tags.get('leisure', '')), ring(pts)))
    for rid, tags, members in rels:
        if tags.get('type') == 'multipolygon' and (tags.get('place') == 'square' or tags.get('highway') == 'pedestrian'):
            for typ, ref, role in members:
                if typ == 'way' and role == 'outer' and ref in ways and len(ways[ref][1]) >= 4 and in_box(ways[ref][1]):
                    squares.append((tags.get('name', ''), ring(ways[ref][1])))

    widths = {'residential': 6.5, 'living_street': 5.5, 'service': 4.5, 'tertiary': 8.0, 'secondary': 10.0}
    streets = []
    for wid, (tags, pts) in ways.items():
        h = tags.get('highway')
        if h in widths and tags.get('area') != 'yes' and tags.get('layer', '0') == '0' and tags.get('tunnel') is None:
            if any(abs(x) < HALF_X + 20 and abs(z) < HALF_Z + 20 for x, z in pts):
                streets.append((tags.get('name', ''), widths[h], pts))

    trees = [t for t in trees if abs(t[0]) < HALF_X and abs(t[1]) < HALF_Z]
    for wid, (tags, pts) in ways.items():
        if tags.get('natural') == 'tree_row' and len(pts) >= 2:
            # a tree every 7 m along the row
            for i in range(len(pts) - 1):
                a, b = pts[i], pts[i + 1]
                n = max(1, int(math.dist(a, b) / 7.0))
                for k in range(n + 1):
                    t = (a[0] + (b[0] - a[0]) * k / n, a[1] + (b[1] - a[1]) * k / n)
                    if abs(t[0]) < HALF_X and abs(t[1]) < HALF_Z:
                        trees.append(t)

    write_cs(out_cs, buildings, museum[2], museum_parts, squares, streets, trees)
    if out_svg:
        write_json(out_svg, buildings, museum[2], museum_parts, squares, streets, trees)
    print(f"{len(buildings)} buildings, {len(museum_parts)} museum parts, {len(squares)} squares, "
          f"{len(streets)} streets, {len(trees)} trees")


def f(v):
    s = f"{v:.2f}".rstrip('0').rstrip('.')
    return (s if s not in ('-0', '') else '0') + 'f'


def pts_cs(p):
    return '{ ' + ', '.join(f"{f(x)}, {f(z)}" for x, z in p) + ' }'


def write_cs(path, buildings, museum, museum_parts, squares, streets, trees):
    L = []
    L.append('// Made by Tools/osm2map.py from OpenStreetMap data, (c) OpenStreetMap contributors, ODbL')
    L.append('// (https://www.openstreetmap.org/copyright). Do not edit: change the script and run it again.')
    L.append('namespace FlickCity')
    L.append('{')
    L.append('    /// <summary>The streets, squares and buildings around MACBA, Barcelona, in metres: x east, z north, the')
    L.append('    /// origin in the middle of the museum\'s forecourt. Points run counter-clockwise seen from above.</summary>')
    L.append('    public static class MacbaData')
    L.append('    {')
    L.append('        /// <summary>Kind (0 plastered flats, 2 old stone), height, height of its underside, then x, z pairs.</summary>')
    L.append('        public static readonly float[][] Buildings =')
    L.append('        {')
    for kind, h, mh, p, wid in sorted(buildings, key=lambda b: b[4]):
        L.append(f"            new float[] {{ {kind}, {f(h)}, {f(mh)}, " + ', '.join(f"{f(x)}, {f(z)}" for x, z in p) + ' },')
    L.append('        };')
    L.append('')
    L.append('        /// <summary>The museum\'s footprint (x, z pairs).</summary>')
    L.append(f'        public static readonly float[] Museum = {pts_cs(museum)};')
    L.append('')
    L.append('        /// <summary>The museum\'s taller parts: height, then x, z pairs.</summary>')
    L.append('        public static readonly float[][] MuseumParts =')
    L.append('        {')
    for h, p, wid in museum_parts:
        L.append(f"            new float[] {{ {f(h)}, " + ', '.join(f"{f(x)}, {f(z)}" for x, z in p) + ' },')
    L.append('        };')
    L.append('')
    L.append('        /// <summary>Paved squares and walks (x, z pairs).</summary>')
    L.append('        public static readonly float[][] Squares =')
    L.append('        {')
    for name, p in squares:
        L.append(f"            new float[] {pts_cs(p)},   // {ascii_name(name)}")
    L.append('        };')
    L.append('')
    L.append('        /// <summary>Streets: width, then the centre line as x, z pairs.</summary>')
    L.append('        public static readonly float[][] Streets =')
    L.append('        {')
    for name, w, p in streets:
        L.append(f"            new float[] {{ {f(w)}, " + ', '.join(f"{f(x)}, {f(z)}" for x, z in p) + f' }},   // {ascii_name(name)}')
    L.append('        };')
    L.append('')
    L.append('        /// <summary>Trees (x, z pairs).</summary>')
    L.append('        public static readonly float[] Trees = ' + pts_cs(trees) + ';')
    L.append('    }')
    L.append('}')
    with open(path, 'w', encoding='utf-8', newline='\n') as fh:
        fh.write('\n'.join(L) + '\n')


def ascii_name(s):
    return s.encode('ascii', 'replace').decode('ascii')


def write_json(path, buildings, museum, museum_parts, squares, streets, trees):
    """Shapes for a quick top-down picture (any polygon drawer will do): squares, streets, buildings, the museum."""
    import json
    items = [{'t': 'poly', 'c': [180, 180, 175], 'p': [c for q in p for c in q]} for _, p in squares]
    items += [{'t': 'line', 'c': [35, 35, 38], 'w': w, 'p': [c for q in p for c in q]} for _, w, p in streets]
    for kind, h, mh, p, wid in buildings:
        g = int(min(235, 80 + h * 4))
        items.append({'t': 'poly', 'c': [g, g - 25, g - 55] if kind == 2 else [g, g, g], 'p': [c for q in p for c in q]})
    items.append({'t': 'poly', 'c': [250, 250, 255], 'p': [c for q in museum for c in q]})
    for h, p, wid in museum_parts:
        items.append({'t': 'poly', 'c': [200, 220, 255], 'p': [c for q in p for c in q]})
    with open(path, 'w') as fh:
        json.dump({'view': [-HALF_X - 10, HALF_X + 10, -HALF_Z - 10, HALF_Z + 10, 3.0], 'items': items}, fh)


def write_svg(path, buildings, museum, museum_parts, squares, streets, trees):
    s = 3.0
    W, H = (HALF_X + 20) * 2 * s, (HALF_Z + 20) * 2 * s

    def P(p):
        return ' '.join(f"{(x + HALF_X + 20) * s:.1f},{(HALF_Z + 20 - z) * s:.1f}" for x, z in p)

    out = [f'<svg xmlns="http://www.w3.org/2000/svg" width="{W:.0f}" height="{H:.0f}" style="background:#444">']
    for name, p in squares:
        out.append(f'<polygon points="{P(p)}" fill="#bbb" stroke="#999"/>')
    for name, w, p in streets:
        out.append(f'<polyline points="{P(p)}" fill="none" stroke="#222" stroke-width="{w * s:.1f}" stroke-linecap="round"/>')
    for kind, h, mh, p, wid in buildings:
        g = int(min(230, 90 + h * 4))
        col = f'rgb({g},{g - 30},{g - 60})' if kind == 2 else f'rgb({g},{g},{g})'
        out.append(f'<polygon points="{P(p)}" fill="{col}" stroke="#000" stroke-width="0.5"><title>{wid} h={h:.1f}</title></polygon>')
    out.append(f'<polygon points="{P(museum)}" fill="#fff" stroke="#00f"/>')
    for h, p, wid in museum_parts:
        out.append(f'<polygon points="{P(p)}" fill="none" stroke="#08f"><title>{wid} h={h:.1f}</title></polygon>')
    for x, z in trees:
        out.append(f'<circle cx="{(x + HALF_X + 20) * s:.1f}" cy="{(HALF_Z + 20 - z) * s:.1f}" r="{2 * s}" fill="#2a2"/>')
    # a 10 m grid
    for i in range(-15, 16):
        out.append(f'<line x1="{(i * 10 + HALF_X + 20) * s}" y1="0" x2="{(i * 10 + HALF_X + 20) * s}" y2="{H}" stroke="#f00" stroke-opacity="{0.6 if i == 0 else 0.15}"/>')
        out.append(f'<line x1="0" y1="{(HALF_Z + 20 - i * 10) * s}" x2="{W}" y2="{(HALF_Z + 20 - i * 10) * s}" stroke="#f00" stroke-opacity="{0.6 if i == 0 else 0.15}"/>')
    out.append('</svg>')
    with open(path, 'w', encoding='utf-8') as fh:
        fh.write('\n'.join(out))


if __name__ == '__main__':
    main(sys.argv[1], sys.argv[2], sys.argv[3] if len(sys.argv) > 3 else None)

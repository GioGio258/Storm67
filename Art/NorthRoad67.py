"""One through road at Wake North Camp. Coordinates are in game metres.

The 1 m routes, quarter-metre clearance and eight-sample surface markings
must be derived from the same centreline. Run via Restore67 before packing.
"""
import numpy as np
from scipy import ndimage as ndi
from scipy.interpolate import CubicSpline
from scipy.spatial import cKDTree


# Surveyed from the marked route. Match the approach at x=50 and the mouth
# of the existing fork south of z=108. Leave the airfield bridge intact.
CENTRE = np.array([
    (50, 156.10), (55, 156.91), (60, 158.04), (65, 159.04), (70, 159.71),
    (75, 160.30), (80, 160.35), (90, 160.31), (100, 160.06), (110, 159.94),
    (120, 159.89), (130, 159.85), (140, 159.79), (150, 159.58),
    (155, 159.23), (160, 158.54), (165, 157.04), (170, 154.56),
    (175, 151.28), (180, 147.14), (185, 142.18), (189, 136.95),
    (192, 131.04), (194.26, 125), (195.54, 119), (196.44, 113), (197.14, 108),
])
WINGS = ((123.9, 201, 30, 14.45), (148.4, 209.3, -60, 9.65), (157.5, 181.1, 30, 14.45))
X0, X1, Z0, Z1 = 50, 215, 108, 250
SURVEY = np.s_[Z0+544:Z1+544, X0+544:X1+544]


def step(a, b, v):
    u = np.clip((v-a)/(b-a), 0, 1)
    return u*u*(3-2*u)


def barracks(x, z, pad, courtyard=False):
    result = np.zeros(np.broadcast(x, z).shape, bool)
    for cx, cz, yaw, length in WINGS:
        c, s = np.cos(np.radians(yaw)), np.sin(np.radians(yaw))
        dx, dz = x-cx, z-cz
        result |= (abs(c*dx-s*dz) < 5.44+pad) & (abs(s*dx+c*dz) < length+pad)
    if courtyard:
        # Enclose both the B and 2A capture polygons, including the door aprons.
        dx, dz = x-140.35, z-189.86
        result |= (abs(.8660254*dx-.5*dz) < 14.6+pad) & (abs(.5*dx+.8660254*dz) < 15.2+pad)
    return result


class NorthRoad:
    def __init__(self):
        distance = np.r_[0, np.cumsum(np.linalg.norm(np.diff(CENTRE, axis=0), axis=1))]
        self.length = distance[-1]
        self.curve = CubicSpline(distance, CENTRE, bc_type=((1, (.999, .046)), (1, (.13, -.992))))
        self.stations = np.linspace(0, self.length, int(np.ceil(self.length*5))+1)
        self.path = self.curve(self.stations)
        tangent = self.curve(self.stations, 1)
        self.direction = tangent / np.linalg.norm(tangent, axis=1)[:, None]
        self.tree = cKDTree(self.path)

    def profile(self, x, z):
        """Projected station, signed offset, north/east and south/west widths."""
        x, z = np.broadcast_arrays(x, z)
        _, i = self.tree.query(np.stack((x, z), axis=-1))
        u, v = self.direction[i, 0], self.direction[i, 1]
        dx, dz = x-self.path[i, 0], z-self.path[i, 1]
        along = np.clip(self.stations[i]+u*dx+v*dz, 0, self.length)
        offset = u*dz-v*dx
        # Narrow smoothly beside the hangar, retaining the cargo canopy and
        # its supports. Widen on the outside of the turn for armoured traffic.
        outer = 5.0-1.13*step(14, 42, along)+1.13*step(89, 110, along)
        inner = 5.0-1.65*step(15, 39, along)-.42*step(56, 72, along)+2.07*step(94, 111, along)
        # The existing road fans out below the survey. Run both edge stripes
        # continuously into its shoulders, independently of the dashed line.
        fork = np.clip((118-z)/10, 0, 1)**1.65
        offset += fork*((x-197.14+.13*(z-108))-offset)
        return along, offset, outer+3.11*fork, inner+.39*fork

    def ground(self, h, roads, grid):
        z, x = np.mgrid[Z0:Z1, X0:X1]
        s, d, north, south = self.profile(x, z)
        pavement = (d < north) & (d > -south)
        if np.any(pavement & barracks(x, z, 1.58, True)):
            raise ValueError("North Camp road encroaches on a building or objective")
        roads[SURVEY] = pavement
        # Remove old junction humps without reshaping the beach, building
        # foundations or the tie-ins outside the red line.
        heights = ndi.map_coordinates(h, self.path[:, ::-1].T+544, order=1)
        grade = np.interp(s, self.stations, ndi.gaussian_filter1d(heights, 10))
        blend = step(0, 5, s)*step(0, 6, self.length-s)
        blend *= step(-.85, 1.1, np.minimum(north-d, south+d))
        blend *= ~barracks(x, z, 1.65)
        h[SURVEY] = np.round(h[SURVEY]+blend*(grade-h[SURVEY]), 2)

        # Use actual voxel centres: a tree, barricade or rock may project
        # onto the new alignment even when its origin is on the verge.
        ix, iz = np.mgrid[X0*4:X1*4, Z0*4:172*4]
        x, z = (ix+.5)/4, (iz+.5)/4
        _, d, north, south = self.profile(x, z)
        inside = (d < north+.23) & (d > -south-.16)
        terrain = ndi.map_coordinates(h, [z[inside]+544, x[inside]+544], order=1)
        q = grid[ix[inside]+1280, :, iz[inside]+1024]
        top = np.arange(q.shape[1])*.25-7.75
        # Keep the original high canopy and buried footings. The tall pole
        # in the obsolete west junction must go with its old barricade.
        headroom = np.where((x[inside] < 100) & (d[inside] > 0), 12., 4.58)
        dy = top[None, :]-terrain[:, None]
        q[(dy > -.05) & (dy < headroom[:, None])] = 0
        grid[ix[inside]+1280, :, iz[inside]+1024] = q

    def plant_mask(self, x, z):
        _, d, north, south = self.profile(x, z)
        local = (x >= X0) & (x < X1) & (z >= Z0) & (z < Z1)
        return ~(local & (d < north+1.08) & (d > -south-1.08))

    def finish(self, old, rgb, paint, chart):
        z, x = np.mgrid[Z0:Z1, X0:X1]
        _, d, north, south = self.profile(x, z)
        new = (d < north) & (d > -south)
        # Seed grass across the retired asphalt, not just the centre dashes.
        # Taper into the original terrain and vary turf across the whole site.
        retired = (old[SURVEY] != 0) & ~new
        green = retired | barracks(x, z, 1.8, True)
        mix = 1-step(1.6, 4.5, ndi.distance_transform_edt(~green))
        variation = 5*np.sin(x*.217+np.sin(z*.17))+4*np.cos((x-z)*.31)
        lawn = np.array([83, 144, 69])+variation[..., None]
        turf = rgb[SURVEY]
        turf[:] = np.rint(turf+(lawn-turf)*mix[..., None])

        # Replace the underlying source roofs on the chart with the three
        # actual in-game wings. Indexing matches SetupCharts (0.5 m cells).
        z, x = np.mgrid[Z0*2:Z1*2, X0*2:X1*2]*.5
        local = chart[2*(Z0+256):2*(Z1+256), 2*(X0+320):2*(X1+320)]
        local[barracks(x, z, 4.2)] = 0
        local[barracks(x, z, 0)] = 128 | 37

        # R road wear, G solid white edges, B broken yellow centre. Alpha
        # comes from the final occlusion bake and is independent of road paint.
        pixels = paint[8*(Z0+256):8*(Z1+256), 8*(X0+320):8*(X1+320), :3]
        pixels[:] = 0
        for k in range(0, 8*(172-Z0), 64):
            row, col = np.mgrid[k:k+64, 0:pixels.shape[1]]
            x, z = X0+(col+.5)/8, Z0+(row+.5)/8
            s, d, north, south = self.profile(x, z)
            margin = np.minimum(north-d, south+d)
            # Retain the original paired wheel wear in each lane.
            w = np.where(d >= 0, north, south)
            tread = np.abs(np.abs(d)-.5*w)-np.minimum(.96, .21*w)
            road = (167+33*np.exp(-np.square(tread/.33)))*step(-.19, .44, margin)
            edge = 1-step(.038, .163, abs(margin-.26))
            dash = step(1.52, 1.69, abs((s+1.63) % 6.7-3.35))
            # The second centre marking belongs to the south fork, outside B.
            yellow = dash*(1-step(.047, .168, abs(d)))
            turn = 1-step(.045, .159, abs(x-(199.89-.415*(z-108))))
            yellow = np.maximum(yellow, turn*(1-step(108.74, 108.88, z)))
            pixels[k:k+64] = np.rint(np.stack((road, 255*edge, 255*yellow), axis=-1))

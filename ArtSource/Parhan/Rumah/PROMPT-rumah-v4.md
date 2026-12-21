# Rumah interior (v4): prompt and Unity notes

## Image-generation prompt

> Pixel art interior map of a cozy one-floor house for a 2D top-down RPG, elevated three-quarter view (camera tilted about 35 degrees): floors and table tops visible from above, back walls and the front faces of furniture visible. 16:9, 960x540 pixel grid, crisp single-size pixels, 1 px dark brown-plum outlines (#2A1E22), warm limited palette, light from the upper left, small soft shadow under every object, even bright lighting.
>
> Layout: a thick warm-brown wooden wall frame around the whole house. Top half split into three rooms by short walls, each with a doorway down into the big room:
> - **Kitchen, top-left:** cream and tan checkered floor, white tiled back wall with a small window, a spice shelf and hanging pans. A tall fridge in the corner, a counter run of wood cabinets with a black stovetop with an oven below and a steel sink. A wooden kitchen island with a plate, a note and a crate of vegetables, three round wooden stools in front of it, and a grey bin.
> - **Bathroom, top-middle:** light blue tiles on floor and wall, mirror over a small vanity sink, a white bathtub against the back wall filled with blue water and bubbles, a white toilet facing the viewer, a green striped bath mat, a small potted plant.
> - **Bedroom, top-right:** dark wood floor, blue wall with wood panelling and a window with a red valance. A tall double wardrobe, a double bed with its headboard against the wall (two white pillows, red quilted blanket with a folded white sheet, wooden footboard), a bedside table with a lamp, a small desk with a chair, and an oval blue patterned rug.
> - **Living room, bottom (full width):** honey wood plank floor, blue wall with wood wainscot, framed pictures, a wall clock and wall sconces. A tall bookshelf full of colourful books on the left, a small table with an open recipe book, and a dining table with a white-and-red checked tablecloth, plates and an orange, with two chairs behind, two in front and one at each end. A TV on a low console against the wall, a floor lamp with a warm glow, and a red rug with a gold diamond pattern and gold border with a small coffee table on it. A green sofa seen from behind, facing the TV, with yellow cushions. Three terracotta potted plants along the bottom wall.
>
> The left and right outer walls are solid, with no doors. The only exit is a doorway in the bottom-right corner of the outer wall, with a brown doormat inside and a grey stone step outside. No text, no labels, no people, no UI.

**Negative prompt:** blur, anti-aliasing, gradients, mixed pixel sizes, isometric diamond grid, straight-down blueprint, perspective vanishing points, photo, 3D render, text, letters, watermark, characters, UI.

## Unity import (bg-rumah-v4.png, 960x540)

- **Texture Type:** Sprite (2D and UI). **Mode:** Single. **Mesh Type:** Full Rect.
- **Pixels Per Unit:** 50. This keeps the same pixel size as the City and Home (0.1 unit per pixel at 1080p): the image becomes 19.2 x 10.8 units, so it exactly fills a camera with Size 5.4. For the old Inside-Home framing (camera Size 10), use PPU 27.
- **Filter Mode:** Point (no filter). **Compression:** None. **Generate Mip Maps:** off.
- **Pivot:** Center, with the sprite placed at (0, 0). Sorting: a background layer behind the Player.

## Collision guide (3/4 view)

Block only the parts the Player's feet cannot stand on, and let the Player walk in front of furniture faces:

- **Walls:** the brown frame plus each back wall face (top rooms: from the top edge down to where the floor starts; living room: the blue wall band).
- **Furniture:** a box over each object's floor footprint, i.e. its lower part. The fridge, counters, bath, bed and wardrobe block their whole floor area; the tall faces above them do not need a collider.
- **Doorways:** keep the three room doorways and the bottom-right entrance open. Put the "go outside" trigger on the entrance mat/step.
- **Draw order:** if the Player can walk behind the island, dining table or sofa, sort by the feet's Y position (the MarketStall script already does this for stalls).

## Clean-up notes for externally generated images

1. Downscale to exactly 960x540 with nearest neighbour; every pixel must be one colour, with no half-tones at edges.
2. Reduce to a palette of about 64 colours or fewer, then fix stray pixels along outlines by hand.
3. Check that the doorway gaps line up with the room walls, and that the outer side walls have no openings.
4. Import with the settings above.

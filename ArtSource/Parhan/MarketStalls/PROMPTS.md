# Market stall prompts (Pasar Kota)

Use: paste the **style lock**, then one **stall prompt**, then the **negative prompt**.
Attach `Stall-1-Produce.png` as a style reference if the generator accepts images.

## Style lock (same for all five)

> 2D pixel art game asset, one market stall, front view seen from slightly above (top-down RPG three-quarter view, camera tilted about 30 degrees), no side walls visible, symmetrical stance, centered. True pixel grid: 80 x 72 pixel sprite, shown enlarged with nearest-neighbour scaling, every pixel the same size. One-pixel dark navy outline (#151924) around the silhouette and around each prop. Limited palette of at most 48 colors, 3 to 4 flat shades per material, light from the upper left, cool shadows. Warm brown plank counter (#4D2B22, #6E3E28, #925832, #B77946, #D6A064), dark plum-brown interior (#241C26) so goods stand out. Canopy fills the top third, goods on a tilted counter in the middle third, plank front and ground props in the bottom third. Cozy hand-crafted Indonesian city market mood. Plain flat #FF00FF background, no ground, no cast shadow.

## Negative prompt

> blur, anti-aliasing, soft edges, gradients, mixed pixel sizes, dithering noise, photo, 3D render, vector art, isometric diamond view, people, animals, readable text, letters, logo, watermark, frame, scenery, floor, cast shadow, cropped edges

## 1. Produce, egg and rice (`STALL_PRODUCE`)

> Market stall with a sloped canvas awning in leaf green (#589C4A) and cream (#EEE0BA) vertical stripes and a rounded scalloped edge. On the counter from left to right: a wooden crate of brown eggs, a large pale lavender bowl heaped with white rice, a crate of red tomatoes, a crate of leafy greens. Jars and garlic on the back shelf. On the ground: an open burlap sack of rice at the left, a woven basket of carrots at the right.

## 2. Poultry and meat butcher (`STALL_BUTCHER`)

> Butcher stall with a sloped awning in red (#C0302E) and off-white (#F0EEE6) stripes and a pointed triangular edge. A metal rail under the awning with hanging sausages, a ham and a plucked chicken. On white butcher paper: a marbled beef cut, a roasted drumstick, two round steaks, a cleaver standing in a wooden block. On the ground: a small A-frame chalkboard with abstract chalk price marks at the left, a crate of meat at the right. Clean and friendly, no blood.

## 3. Seafood and coastal catch (`STALL_SEAFOOD`)

> Fishmonger stall with a sloped awning in ocean blue (#366EB6) and white stripes and a wavy edge. A fishing net on the back wall, dried fish hanging from cords on both sides. On the counter: three shallow metal trays of crushed ice with whole fish, a large orange shrimp and clams. On the ground: a crate with an orange crab at the left, a banded wooden water barrel with fish tails sticking out at the right.

## 4. Spices, sambal and santan (`STALL_SPICES`)

> Spice stall with a tall peaked tent canopy, a single point in the middle, panels in terracotta (#B0462C), turmeric gold (#DE9E3C) and olive (#7E6C3C), zigzag edge with gold tassels. A full shelf of colorful spice jars, strings of dried red chilies on the posts. On the counter: a clay bowl with a yellow spice cone, mortar and spice bottles, a glass jar of red sambal with a checkered cloth lid, a lavender pitcher of white coconut milk, a clay bowl with a red spice cone. On the ground: two clay pots at the left, whole coconuts and one split coconut at the right.

## 5. Specialty and dry goods (`STALL_SPECIALTY`)

> Mysterious specialty stall with a two-tier pagoda-style roof in deep violet (#5C3E84) and lilac (#7A58A0), upturned corners, gold trim and small gold four-point stars. Two glowing amber paper lanterns hang under the roof, a blank wooden sign in the middle. Old colorful books on the back shelf. On the counter: glowing teal, pink and amber jars, a large open recipe book in the center, rolled parchment scrolls tied with red ribbon. On the ground: two sacks of dry goods at the left, a wooden chest with gold bands at the right.

## Cleaning up a generated image

1. Remove the #FF00FF background with a hard threshold (no feathering).
2. Scale to exactly 80 x 72 with nearest neighbour. Alpha must be only 0 or 255.
3. Keep the stall's feet on the bottom row and centered, so the collider still lines up.
4. Save over the same file name in `Assets/Sprite/Enviorement/Props/Market-Stalls`. Unity keeps the import settings, data and prefab links.

Generators rarely produce a true 80 x 72 grid. Expect to retouch the result by hand.

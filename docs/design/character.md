# Mo: how to draw and animate the character

Read this file before you draw or change Mo. It is for people and for agents.
`mo/mo-hello.svg` is the starting file for every new pose.

## Before you add a pose
Use an existing pose first, with its motion. Add a new one only when all three are true:
- A real screen needs it now.
- No existing pose fits.
- It is clear at 64 px, in day and night mode.

## Poses
| File | Used for | Motion |
|---|---|---|
| `mo-hello.svg` | visitor home, account, first search, corrected spelling, word already saved | waves twice |
| `mo-search.svg` | a search is running | sways until the answer comes |
| `mo-found.svg` | word saved, correct answer | jumps once |
| `mo-retry.svg` | invalid word, wrong answer | the pencil moves twice |
| `mo-sleep.svg` | daily limit reached | three breaths |
| `mo-empty.svg` | no saved words | the rod dips twice |
| `mo-listen.svg` | the "Listen and choose" game | sways while the sound plays |
| `mo-read.svg` | Topics | the eyes move twice |

## The file
- The canvas is `viewBox="-10 -10 220 220"`. The file stays under 2 KB.
- The parts are groups, always in this order: `mo-legs`, `mo-arm-left`, `mo-arm-right`, `mo-body`, `mo-eyes`, `mo-mouth`, `mo-accent`, `mo-prop`. All of them are inside `mo-figure`. A pose can leave out the legs, the accent or the prop.
- Open eyes keep their pupils in a `mo-pupils` group, so they can move.
- Limbs and accent use `currentColor`. One file then works in day mode (black) and in night mode (white).
- No `id`, no `<style>`, no `<text>`, no image, no gradient, no filter. An `id` would be repeated when two Mos are on the same page.

## What never changes
- The body: copy its path from `mo-hello.svg`, without editing it.
- The colors: `#5BC8FF` body, `#FFD84D` object, `#FFB3C7` tongue and eraser, `#08080A` and `#FFFFFF` for the face.
- The line widths: 7 for limbs and closed eyes, 10 for the accent, 6 for the mouth. The two dots of `mo-sleep.svg` are 14.
- The line ends are round.

## What a pose can change
- the direction of the eyes
- the mouth: smiling or calm
- the arms and the legs
- the accent mark
- one object, mainly yellow

## Never
- Mo is never sad, angry, worried or crying.
- No flags, and no religious or political signs. Topics can be about sensitive news, and Mo does not take sides.
- No second object and no second character.

## Motion
- Animate only `transform` and `opacity`. They do not make the browser compute the page layout again.
- Use CSS only, no animation library. All the motion is in `mo/mo.css`.
- `mo.css` finds the pose with `data-pose="hello"` on the inline SVG. For `listen`, add `data-playing` while the sound plays.
- A motion stops within 5 seconds. Only `search` and `listen` repeat, and only while the search or the sound is running.
- One Mo moves at a time on a screen.
- One exception: on the visitor home, the pupils follow the pointer or the last tap. They move only when the user moves, and they stay still when the device asks for reduced motion.
- When the device asks for reduced motion, Mo is still. The still drawing must be enough to understand the screen.
- On the website, Mo is inline SVG, because CSS cannot reach the parts of an `<img>`.
- A future mobile app uses the same files and the same durations.

## Check before you commit
1. Compare the new file with `mo-hello.svg`: same body path, same order of parts, same line widths.
2. Look at it at 64 px and 168 px, on `#EDF4F8` and on `#08080A`.
3. Turn on reduced motion and look again.
4. Add the pose to the table above.

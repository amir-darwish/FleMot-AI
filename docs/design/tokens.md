# Design tokens

Day mode is the default. Night mode is an option.
Contrast is the lowest value on the background and on the surface, rounded down.

## Colors
| Role | Day | Night | Contrast, day / night |
|---|---|---|---|
| Background | `#EDF4F8` | `#08080A` | |
| Surface (cards, fields) | `#FFFFFF` | `#17171B` | |
| Text | `#08080A` | `#FFFFFF` | 18.0 / 17.8 |
| Muted text | `#55555E` | `#A9A9B2` | 6.6 / 7.6 |
| Link | `#0A6496` | `#5BC8FF` | 5.7 / 9.4 |
| Keyboard focus outline (3 px) | `#0A6496` | `#5BC8FF` | 5.7 / 9.4 |
| Success | `#0F7A48` | `#5FE0A0` | 4.8 / 10.7 |
| Error | `#B9301F` | `#FF6B5E` | 5.3 / 6.3 |
| Field border | `#6F808B` | `#7C7C88` | 3.6 / 4.3 |
| Decorative line | `#C9D6DE` | `#34343C` | not for controls |

Some colors always come as a pair, with the text color that goes on them:

| Role | Day | Night | Contrast, day / night |
|---|---|---|---|
| Primary (Mo, search button, highlight) | `#5BC8FF` + `#08080A` | same | 10.6 |
| Main action (save button) | `#08080A` + `#FFFFFF` | `#5BC8FF` + `#08080A` | 20.0 / 10.6 |
| Delete button | `#B9301F` + `#FFFFFF` | `#FF6B5E` + `#08080A` | 5.9 / 7.1 |
| Mo's bubble | `#FFD84D` + `#08080A` | same | 14.4 |
| Sense label | `#DDF1FD` + `#0A4F78` | `#34343C` + `#FFFFFF` | 7.5 / 12.3 |

Blue and yellow are never text colors in day mode: they are too light to read.
Success and error always come with an icon or words, never color alone.

## Fonts
- Unbounded 800: the searched word and the logo style only.
- Figtree 400 and 700: all other text in Latin letters.
- IBM Plex Sans Arabic 400 and 700: Arabic and Dari text.

All three use the SIL Open Font License, which allows web use.
Checked: French accents and œ, German, Spanish, Arabic and Dari letters.

## Type scale
| Use | Size / line height |
|---|---|
| Small label | 14 / 20 px |
| Text, translation | 16 / 24 px |
| Button, field, sentence on phone | 18 / 28 px |
| Title, sentence on desktop | 24 / 36 px |
| Searched word | 32 / 40 px |
| Welcome title | 32 / 40 px, 48 / 56 px on desktop |

A searched word longer than 11 letters uses 24 px. If it still does not fit, it wraps.
Shorter words use `clamp(1.5rem, 9vw, 2rem)`, so they still fit when the user enlarges the text.
In CSS, sizes are written in `rem`, so they follow the browser's text size setting.

## Spacing and shape
- Spacing: 4, 8, 12, 16, 24, 32, 48 px.
- Corners: 8 px for the highlight, 24 px for cards, fully round for buttons and fields.
- Main buttons and fields are at least 56 px high (`min-height`). Nothing tappable is smaller than 44 px.

## Layout and icons
- The content is at most 1120 px wide. Forms, settings and the first search are at most 640 px wide.
- There is one breakpoint, 900 px. Below it: one column, navigation at the bottom. From it: two columns, navigation at the top.
- Icons come from Lucide only (ISC license).

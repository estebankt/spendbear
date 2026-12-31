# SpendBear design system

SpendBear is a tool people open to check numbers. The landing page may take its time; the app may not. Both use the same colours, type and components, at two densities.

Code: tokens live in `frontend/src/app/globals.css`, fonts in `frontend/src/app/fonts.ts`, shared components in `frontend/src/components/ui/`. The project uses Tailwind v4, so there is no `tailwind.config.*`; `@theme inline` in `globals.css` does that job.

## What we took from the references

| Source | Kept | Left out |
|---|---|---|
| kiraa.ai | Small mono indices, numbered navigation, short statements, near-black and white | Gradients, scroll theatre, all-caps navigation |
| jlsolutions.au | Large tight headlines, hairline-separated fact lists, product UI as the illustration | Underlined and coloured headline words, floating navigation, shadows |

## 1. Two densities

A layout sets `data-density` once. Components read the variables and never check which density they are in.

| Token | Utility | `editorial` | `compact` |
|---|---|---|---|
| `--section-y` | `py-section` | 72px, 112px from 1024px | 20px |
| `--gutter` | `px-gutter` | 20px, 40px from 1024px | 16px, 24px from 1024px |
| `--card-pad` | `p-card` | 20px | 16px |
| `--cell-x` | `px-cell` (first and last cells use `card`) | 16px | 12px |
| `--row-h` | `h-row` | 44px | 40px |

**Editorial** (`(marketing)` routes)
- Sections are numbered `01`–`05`, and the header navigation repeats the numbers. Features inside `02` are numbered `2.1`, `2.2`, `2.3`.
- Index and section name sit in a narrow left column, content in a wide right one. A hairline separates sections; backgrounds do not alternate.
- The hero and the closing call to action are not numbered.
- Product UI is the only illustration, and it renders with the app's own components.

**Compact** (`(dashboard)` routes)
- No numbered sections and no display type. The page title is 20px.
- One strip of figures per page, in a single bordered row, not separate cards.
- Tables use 40px rows and 13–14px text. Text is left-aligned, amounts right-aligned.
- Below 768px, tables fold category and date under the merchant name. They never scroll sideways to reach an amount.

## 2. Colour

Light and dark follow the device, or the choice under Settings (`data-theme` on `<html>`). Each token in `globals.css` holds both values with `light-dark()`. Components use semantic names only: no hex values, no Tailwind palette colours, no `dark:` variants.

| Token | Light | Dark | Use |
|---|---|---|---|
| `canvas` | `#FAFAF8` | `#121311` | Page background |
| `surface` | `#FFFFFF` | `#1A1B19` | Cards, tables, dialogs |
| `sunken` | `#F1F1ED` | `#242522` | Table headers, meter tracks, hover |
| `line` | ink at 12% | white at 12% | Hairlines |
| `control` | ink at 50% | white at 42% | Input and button outlines |
| `ink` | `#171816` | `#F1F1EC` | Primary text |
| `muted` | `#5E605A` | `#A5A79F` | Labels, secondary text |
| `accent` | `#24487F` | `#9DBBEA` | Primary buttons, links, active states, proportion bars |
| `on-accent` | `#FFFFFF` | `#10192A` | Text on accent |

**Financial states.** These mean money and nothing else.

| Token | Light | Dark | Use |
|---|---|---|---|
| `positive` | `#1B6B45` | `#74C69D` | Income, positive net, budget within limit |
| `negative` | `#A93628` | `#F0988B` | Expense, negative net, budget over limit |
| `warning` | `#855700` | `#DDB35C` | Budget near its limit |

- Failures and form errors use `danger`. It shares a hue with `negative` but is a separate token, so either can change alone.
- State is never carried by colour alone: amounts have `+` or `-`, budgets say "Over" or "Near limit".
- Proportions use `accent`. Being a large category is not good or bad.
- Category icons have muted tints in `lib/category-look.ts`. Customers choose from the same tints and icons for their own categories. They help recognition only, and the category name is always present.

## 3. Type

- **Geist Sans** for everything, **Geist Mono** for section indices and IDs only. Amounts stay in Geist Sans.
- Both load through `next/font`: self-hosted, with size-adjusted fallbacks.
- Icons are a self-hosted subset of Material Symbols. The `Icon` component reserves a fixed square, so nothing shifts while the font loads. To add an icon, regenerate the subset (instructions in `fonts.ts`).

| Role | Size | Weight |
|---|---|---|
| Hero | 44px to 88px, fluid | 600, -0.045em |
| Section statement | 28px to 44px, fluid | 600, -0.03em |
| Marketing body | 17–18px | 400 |
| Page title | 20px | 600 |
| KPI figure | 22px | 600 |
| Table and body | 13–14px | 400 or 500 |
| Label | 12px, sentence case | 500 |

**Numbers.** `font-variant-numeric: tabular-nums` is set on `body` and on form controls, so amounts, dates, percentages and table rows always align. Do not set `proportional-nums` on data. Money always shows two decimals.

## 4. Components

- **Cards** are flat: surface, 1px `line`, 6px radius. No shadow, gradient, blur or hover lift. Do not nest cards.
- **Dialogs** and dropdowns sit above the page by border and scrim, not shadow.
- **Meters** are 6px tall, with the value written beside them.
- **Buttons** are primary (filled accent), secondary (outlined) or ghost. One primary per view.
- **Switches** apply right away. Forms with a save button don't use them.
- **Focus** is a 2px accent outline on every interactive element.
- **Loading** uses skeletons in the shape of the coming content. **Empty** states say what is missing and what to do next. **Errors** never fall back to showing `$0.00`.

## 5. Motion

Motion shows what changed. It never makes anybody wait, and nothing bounces.

- Colour changes take 120ms, in CSS. Everything else takes 180ms, set once in `MotionProvider`. Don't pass a `transition` of your own.
- We use `motion` (the successor of Framer Motion) through `motion/react-m`, which keeps the download small.
- **Pages** fade in. **Dialogs** and dropdowns fade and move by 4 to 8px. Render them inside an `AnimatePresence`, or they disappear without fading out.
- **Rows** fade when one is added or removed. Changing a filter or page replaces the list without motion.
- **Bars** grow when they appear, on load too. Figures never count up: a number on screen is always the real one.
- With `prefers-reduced-motion: reduce`, all of it is off, including the skeleton pulse.

## 6. Copy

- Name things plainly: "Income", "Spent", "Net", "Savings rate".
- Say what the product does, with its limits. Do not claim usage numbers, security properties or features the code does not have.
- Sample data is labelled as sample data. The signed-in app never shows invented figures.

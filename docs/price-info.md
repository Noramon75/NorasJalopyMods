# Price ratings and Buy and sell value

Two mods for the inspector notepad of the six trade goods. Their hook is listed in [architecture.md](architecture.md#hooks); the text is built in `src/Shared/PriceRating.cs`.

## The game's notepad

`DragRigidbody.Update` writes the price line of a picked-up object (game 1.0):

- in a shop (not purchased): `Einkaufswert : 7.3` (buy value),
- once purchased: `Verkaufswert : 3.6` and below it `(Einkaufswert : : 7.3)` (sell value, then the buy value in brackets).

The labels come from the game's localization (`Language.Get("ui_pickup_15"/"ui_pickup_14", "Inspector_UI")`); the examples are the German ones.

## Price ratings

Rates the price that matters in the situation: the buy value in a shop, the sell value once purchased. One symbol rates it: `>`, `≫`, `⋙` a good price for the player, `<`, `≪`, `⋘` a bad one, none an average one; after it comes the average of the regular range, for example `Eink.: 7.3 ⋙ Ø13.8`. The game's buy line stays in brackets.

## Buy and sell value

Shows both values, also in a shop, buy value first and without brackets:

```
Eink.: 7.3
Verk.: 3.6
```

Both mods also set the price line to the game's normal price colour (`DragRigidbody.blue`). The game colours that line only for engine parts (red at sell value 0, orange when worn, otherwise blue) and leaves it unchanged for other pickups, so a trade good showed the colour of the part inspected before, for example a red price (user screenshot, 2026-11-28).

Together with Price info both lines get the rating, for example `Eink.: 7.3 ⋙ Ø13.8`. The notepad's price label holds about 23 characters per line (134 pixels at font size 16, NGUI shrinks the font when the text does not fit); a longer line wraps and the font shrinks (user screenshot, 2026-11-28). The label is only 26 pixels high, one line at font size 16. NGUI wraps at most `height / line height` lines and drops the rest without shrinking, also for the game's own two-line text (`Verkaufswert` and `(Einkaufswert)`, of which only the first line shows). Setting a larger height had no effect (test 6, 2026-11-28: still 134x26 afterwards; the label is neither anchored nor bound to an aspect ratio, log of test 8, so the reason stayed open). With the mods' two lines the label therefore switches to the overflow ResizeHeight, which sizes the height to the text, and for every other object the game's overflow and size come back. Both lines show in game (user, test 7, 2026-11-28). That was also the case of the wine: a found good has the buy value 0, and its sell line was invisible. Both mods shorten the game's labels (the first word, or the first four letters and a dot: `Einkaufswert` becomes `Eink.`, `Buy Value` becomes `Buy`) and use one symbol per rating (user, 2026-11-28); `Verk.: 999.99 ⋘ Ø99.9` has 21 characters.

## Rating

- The reference is the good's regular price range over all countries and economy states, without the anomalies listed in [trade-prices.md](trade-prices.md): buy 0.5 × base minimum to 1.5 × base maximum, sell 0.25 × base minimum to 2.0 × base maximum; coffee sell uses the buy range because the game sets the coffee sell price to its buy price. The average is the middle of that range.
- The range is split into seven equal bands, from `⋙` over the middle band (no symbol) to `⋘`; buying, cheap is good, selling, dear is good. Prices outside the range fall into the outer bands.
- Other objects, unknown goods, and a price of 0 get no rating; other objects keep the game's text.
- The notepad label does not render NGUI's color markup (user report, 2026-11-26, version 1.2.0); the rating is therefore plain text.

## Verification status

- Core tests: rating bands, averages, and the notepad texts of both mods. In game: version 1.2.0 showed the rating of version 1.2 (`Einkaufswert : 1.7 (--)`, user report 2026-11-26); the texts of version 2.0 work in game (user, test 7, 2026-11-28: both price lines). A good found in the car with buy value 0 (wine, user screenshots 2026-11-28) showed only the buy line; it could not be reproduced again and is not explained by the code, so the `price info:` log line (debug messages on) records the game's and the mod's text.

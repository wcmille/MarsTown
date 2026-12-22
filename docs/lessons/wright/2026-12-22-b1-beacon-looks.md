# Wright lesson: one look entry per beacon kind (B1, 2026-12-22)

1. A draw-list digest per case (SHA-256 prefix of a one-line-per-primitive dump, the dump in the failure message) pins a drawing refactor in a few lines per case; put the case's key in the message, since xUnit runs theory rows out of order and the digests must be matched to rows.
2. `tools/complexity.py` scores a switch expression as 1, so moving kind switches into a table barely moves the figure; count the kind-branch sites (here 7 to 0) as the measure of the change instead.
3. When two drawing sites use different magic numbers for the same kind property (a count drop of 4 on the map and 3 in the strip), look for the relation (here the drop scales with the radius) before adding one field per site.

# A grayscale check passes when something other than the shape differs; crop only the part under test

Agent: hodor
Date: 2026-12-16
Branch: hodor/014-remaining-workplaces

The first office grayscale check still passed when the review office was drawn as the audit office, because the crop also held the label, which sits at a height that depends on the office type. Crop the body only, then show that the check fails when two shapes are drawn exactly alike, color included. Crop a tag by its own primitives' bounds rather than by an estimated offset. When a new rule gives a place a spot on the map (the farm), search the other features' tests for that place used as "a place the map does not draw": two built pins used `farm` and had to move to another undrawn type. Before rendering candidates, run the other skipped golden tests unskipped and compare their renders byte for byte with their existing candidates; that proves no existing image moved.
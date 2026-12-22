# Deliberate breaks made together can mask each other

Agent: wright
Date: 2026-12-22
Branch: wright/g1-beacon-controller

Breaking several sites at once (note 10) is cheap, but a break upstream can hide one downstream: widening a lookup
to every kind made the "first kind by default" break pass, and a constructor that ignored its argument hid a wrong
argument at the caller. When two breaks sit on the same path (one feeds the other), run them in separate batches, and
read the failure list to see that each break has its own failing pin before calling a site pinned.
When click targets are encoded as id strings shared by a drawing class and a controller, a closed set of records
(each with its id and hit part, plus one parse) is a small owner that removes the prefix slicing from the controller;
pin the whole draw list by hash first, since every id is in it.

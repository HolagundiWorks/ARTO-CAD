# 0004: Drawing versions and the Concept tab

**Versions.** `VERSION` saves the whole drawing as a DXF in `<drawing>.versions` beside it, with the tabs it is a
version of. Comparing and restoring touch only the layers those tabs own (A- and unknown: Working; E-, M-:
Electrical; P-: Plumbing; S-: Structural; L-, C-: Site; SK-: Concept), so restoring the electrical layout leaves the
walls as they are now. A restore first saves the current drawing as a version. Versions are never written over or
deleted by the app.

There is no record of which object became which, so a moved object shows as one gone and one new.

**Concept.** Sketches are on `SK-` layers, shown on the Concept and All tabs only, left out of counts and schedules.
What is drawn on the Concept tab goes to `SK-CONC`.

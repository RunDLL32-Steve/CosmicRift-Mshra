Review status: ready-for-review

# Branch log: claude/fix-overlapping-structures

Scope: a bug in the playable slices of RT-F055 to RT-F057 and RT-F264, found by the December 24, 2026 bug hunt (S-1). A structure built within range of an older one could never be used.

Stacked on `claude/project-thread-uu9ey3` (PR #159) at 3aa6c82, which adds the Missile Manufactory. Merge after #159.

## December 24, 2026

-   `StationProfileSession.SitesAt` lists every site in range; each order goes to the named site or the first that offers it.
-   The station screen has a button for the next site in range.

Verified in the cloud container: the unit and integration numbers are in the pull request. The client build and the Godot smoke test, which has a new step for this, run only in Windows CI. The new button was not seen in a rendered capture.

Resume point: independent review.

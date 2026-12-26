# Raise for regulars: how it got into the mod

In `code-mod/` since 24 December 2026, together with the other session's changes of 14:05 (no price cap by name, faster copying).

- `before-merge/`: the mod just before that, to go back to. Delete it when the new version is accepted.
- `hold.patch`, `Hold.cs`: the first version of the rule, only of historical use.

Settings for testing (`--set`): `Hold`, `RaiseShare`, `RaiseUnit`, `Anger`, `Patience`, `Raises=0` (AI companies never raise), `Price=4` (the player raises), `LaterMonths=60 Later=4` (the player's price changes after five years). `Raises=0 Hold=0` turns the rule off. With `--own "2D Editor:best:1:36:sole"` the player first buys every modern rival.

# Eviscerate rotation

Select **Eviscerate** in SkillFlow. This rotation is intended for the low-budget
two-Greentusk setup, not the Shock and Awe autobomber.

In the rotation settings, match each key to its in-game binding. Defaults are
right mouse for the trigger, numpad 6 for Engage, mouse 4 for Eviscerate, Q for
Whispers of the Damned, F for Sandblast and Y for Rending Dash. Leave the
trigger unbound in the game. Hover over a key button and press a key to change
it. Do not assign the trigger to an output skill.

With the character and skills loaded, select the internal skill ID from each
dropdown. Engage and Eviscerate have initial IDs; verify them against the live
list. Whispers, Sandblast and Rending Dash must be selected manually. An
unselected or unavailable skill is skipped. Use Whispers, not Infernal Cry:
the buff check is specific to Whispers. Slicing Winds is not automated.

Hold the trigger to use Sandblast when its per-skill Glory reaches its reported
maximum and the skill is ready, even without a target or while a Sand Disk is
active. Sandblast is skipped if its current or maximum Glory is unavailable
unless the optional icon fallback is enabled.
These Glory readings still need live verification. The optional **Experimental:
detect Sandblast Glory from its icon** setting uses the on-screen icon when the
Glory component has no matching reading. It samples only the icon while the
trigger is held and the game is foreground; images are held in memory and never
saved. This fallback is experimental: an obscured icon, display changes, or
other visual effects can prevent or misidentify detection. Test it carefully
and disable it if it behaves unexpectedly. Near a hostile enemy, the
rotation approaches with Rending Dash when enabled and sufficiently far away,
refreshes Whispers, and alternates Engage without Frenzy charges with
Eviscerate when charged. It waits while a skill is in use; Engage has a shorter
retry delay while other skills retain the configurable cast protection. The game must be
foreground with chat and large panels closed. Release the trigger to stop.
Disable automated Dash to reserve its cooldown for emergencies.

This implementation has not yet been verified in live combat. Test in a safe
area first: confirm the selected IDs, mouse 4 input, Frenzy and Whispers buff
detection, Sandblast availability (including Glory), and that Eviscerate is
not interrupted. Increase the extra cast protection if needed. The combat log
and debug monitor show the selected actions; stop using the rotation if any
behaviour is unexpected.

Enable **Show Eviscerate diagnostics** to inspect live buff IDs, skill
readiness and the last rotation decision while troubleshooting. The displayed
decision is retained after releasing the trigger.

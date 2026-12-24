# Eviscerate rotation

Eviscerate is selected automatically on first load; an existing selection is
preserved. This rotation is intended for the low-budget
two-Greentusk setup, not the Shock and Awe autobomber.

In the rotation settings, match each key to its in-game binding. Defaults are
right mouse for the trigger, numpad 6 for Engage, mouse 4 for Eviscerate, Q for
Whispers of the Damned, middle mouse for Infernal Cry, F for Sandblast and Y
for Rending Dash. Leave the
trigger unbound in the game. Hover over a key button and press a key to change
it. Do not assign the trigger to an output skill.

With the character and skills loaded, select the internal skill ID from each
dropdown. Engage and Eviscerate have initial IDs; verify them against the live
list. Whispers, Infernal Cry, Sandblast and Rending Dash must be selected
manually. An unselected or unavailable skill is skipped. Whispers and Infernal
Cry can be enabled independently; the build guide recommends replacing
Whispers with Infernal Cry at higher investment. Slicing Winds is not
automated.

By default, Whispers is used only when the selected target is rare or unique
(including bosses classified as unique). Enable **Use Whispers on normal and
magic enemies** to use it on all recognized target rarities. Infernal Cry is
disabled by default for new settings, but an existing enabled setting is
preserved.

Infernal Cry is prioritized before other skills when a rare or unique enemy,
or at least three enemies, are near the player and a target is selected. Its
base radius is 4 metres; the default 40-grid-unit range is an estimate and can
be adjusted for area modifiers and live behaviour. Monster power varies by
type and rarity, so enemy count is not an exact power measurement. Raging Cry
support grants Rage based on counted power; Infernal Cry alone does not.

Infernal Cry's enemy destabilisation lasts 8 seconds, whereas its melee attack
empowerments are consumed by attacks and expire after 15 seconds. The host has
no verified live remaining-empowerment reading here, so the rotation estimates
remaining uses from its own attack attempts. The default estimate is two
attacks; adjust it to match your build (the guide's particular setup uses
nine). Manual attacks, failed inputs, support gems and other effects can make
the estimate inaccurate. The default minimum recast interval is eight seconds;
it can be adjusted for cooldown modifiers or to allow earlier charge bypass.
Cooldown bypass may consume an Endurance Charge. Live verification is needed.
See [Infernal Cry](https://poe2db.tw/us/Infernal_Cry),
[Raging Cry](https://poe2db.tw/us/Raging_Cry), and
[Warcry mechanics](https://www.poe2wiki.net/wiki/Warcry).

Hold the trigger to use Sandblast when its per-skill Glory reaches its reported
maximum and the skill is ready, even without a target or while a Sand Disk is
active. When native Glory is unavailable, the enabled-by-default experimental
icon fallback checks the visible Sandblast skill icon instead. It samples only
while the trigger is held and the game is foreground; images are not saved.
The host must still locate the icon correctly. Obscured icons, display changes,
and visual effects can prevent or misidentify detection. Two matching samples
confirm a full icon; after an attempted cast, two non-full samples rearm it.
If the icon remains full, a retry is allowed after three seconds, with fresh
confirmation, so a failed cast or missed consumption cannot block it forever.
Disable **Experimental: detect Sandblast Glory
from its icon** if behavior is unexpected.
Native Glory entries are matched to Sandblast by their reported skill address,
not the component dictionary key. Ambiguous or invalid readings are ignored.
Use an ExileCore2 version with the fixed Glory component (2a18 or later).
After PoE 2 patch 1.0.1, an outdated ExileCore2 may report a 100-second cast
time and no maximum Glory. The temporary cast-time fallback replaces only that
100-second reading with a configurable 1000 ms default, followed by the normal
cast protection. Disable the fallback or adjust it if it interrupts your skills.
The optional temporary Sandblast maximum defaults to 0 (off); only set it to
your actual maximum Glory when the host cannot report it. An incorrect value
can trigger Sandblast too early. The reported maximum takes precedence once
available. Update ExileCore2 when a compatible version is released.
Near a hostile enemy, the rotation approaches with Rending Dash when enabled
and sufficiently far away, refreshes enabled warcries, and alternates Engage without Frenzy charges with
Eviscerate when charged. It waits while a skill is in use; Engage has a shorter
retry delay while other skills retain the configurable cast protection.
By default, the reported latency increases the post-cast protection if it
exceeds the existing protection. Invalid or unavailable latency pauses the
rotation and logs an error; disable **Compensate for reported latency** if the
host cannot provide a reliable value. A configurable 0-30 ms random delay is
also added after each action (default maximum 10 ms; set to 0 to disable).
Neither feature prevents detection or account bans: game-interacting automation
is prohibited by GGG policy. The game must be
foreground with chat and large panels closed. Release the trigger to stop.
Disable automated Dash to reserve its cooldown for emergencies.

Test in a safe area first: confirm the selected IDs, mouse 4 input, Frenzy and
Whispers buff detection, Sandblast availability (including Glory), and that
Eviscerate is not interrupted. Increase the extra cast protection if needed. The combat log
and debug monitor show the selected actions; stop using the rotation if any
behaviour is unexpected.

Enable **Show Eviscerate diagnostics** to inspect live buff IDs, skill
readiness and the last rotation decision while troubleshooting. The displayed
decision is retained after releasing the trigger.

SkillFlow stores rotation settings and rotation backups in `config` inside the
plugin folder. On first startup it copies missing files from the previous
host-managed SkillFlow configuration without deleting or overwriting them.
ExileCore2 still manages its own shared plugin settings separately.

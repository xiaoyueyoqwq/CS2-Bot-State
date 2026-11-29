# CS2-Smarter-Bot
CS2-Smarter-Bot is a plugin based on CounterStrikeSharp that aims to make bots smarter.

This xiaoyueyoqwq fork carries deployment-specific behavior patches on top of upstream v1.10.6. The loaded plugin version is `1.10.6+fork.3`.

Relative to upstream v1.10.6 this fork adds:

1. Optional idle-repath interval (`EnableCustomIdleRepath`, default off = native 5s)
2. Stop clearing `IsWaitingBehindFriend` / `PoliteTimer` every tick
3. Per-round unique first-shot reaction delay (`EnableReactionDelay`, default 180-300ms ±5%)
4. Optional stuck-loop break (`EnableStuckLoopBreak`): stop per-tick jump-timer wipes while stuck, skip air crouch-boost, and abandon LookAt after repeated failed unstuck bumps
5. Optional reaction-delay diagnostics (`EnableReactionDelayDiagnostics`, default off): log assigned reaction time, visibility acquisition, and first-shot timing relative to `FireWeaponTimestamp`
6. Optional reacquire trigger suppression (`ReactionDelay.ReacquireSuppressionMilliseconds`, default 0/off): keep the trigger suppressed briefly after losing visibility so a same-tick reacquire cannot bypass the reaction delay

The upstream direct BotController usercmd-suppression calls are retained because the deployment uses BotController v0.9.2 or newer.

# Requirement

[CS2-Bot-Controller](https://github.com/XBribo/CS2-Bot-Controller)

# Features
1. Keeps bots always active

2. Fixes most bot stuck issues

3. Improves bots' movement

4. Allow bots to spam smoke and tweak bots' vision in smoke to make it more reasonable

5. Each bot has a chance to anti-flash, according to the visible duration of the flash

6. Fixed bots' FOV to align with human players

7. Allows bots to spray at any range

8. Refines bot behavior logic

9. Fixes an issue where bots would only aim without shooting


<img width="464" height="433" alt="smarter" src="https://github.com/user-attachments/assets/43ed231f-a79e-456d-8a25-862d476ccad4" />

# Installation
1. Download the latest **BotController-MM.zip** and **BotController-CSS-API.zip** from [CS2-Bot-Controller](https://github.com/XBribo/CS2-Bot-Controller/releases)

2. Extract the folders and upload them to `game/csgo/addons` on your server

3. Download the latest **BotState.zip** from [Releases](https://github.com/ed0ard/CS2-Smarter-Bot/releases)

4. Extract the folder and upload it to `game/csgo/addons/counterstrikesharp/plugins` on your server

5. Restart your server

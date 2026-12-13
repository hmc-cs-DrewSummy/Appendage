# Appendage

A physics-driven 3D platformer whose base mechanics combine **Getting Over It**, **Panzer Ball**, and **Marble Blast Ultra**: you are a rolling sphere with a powerful gimbaled appendage used to vault, climb, and launch yourself through levels.

> Developer notes on the physics architecture and the rules that must not be refactored live in [AGENTS.md](AGENTS.md).

## Controls

| Action | Gamepad | Keyboard / Mouse |
|---|---|---|
| Move ball | Left Stick | `W` `A` `S` `D` |
| Move appendage | Right Stick | Arrow keys / `I` `J` `K` `L` |
| Rotate camera | `LB` / `RB` | `Q` / `E` (or Mouse X) |
| Mute appendage (phase through terrain) | `LT` (hold) | `Left Shift` (hold) |
| Reset / respawn | Select / View / Share | `R` |
| Jump (optional) | `A` / Cross | `Space` |

---

## Possible Extra Mechanics

- Double jump
- Pogo-stick jumping
- Making the appendage permeable on command
- Shooting / trebucheting projectiles and explosives

---

## Possible Game Formats

### Battle Royale
- Hexagonal platforms slowly receding into the ocean.

### Single-Player Platforming
- In the style of *Run Jump Fail* / *Swervle* ([video](https://www.youtube.com/watch?v=YqY8liMCwEs)).
- A daily challenge that showcases the fastest players on Instagram.

### Asymmetrical Social Deception (Marble Blast–style)
- Power-ups are earned by completing objectives, such as knocking off NPCs.
  - Maybe power-ups are purchased instead.
- Each level is a descent to a goal, like a Marble Blast Ultra level.
- The game ends when everyone on one team is dead.
- Villains get a larger fog-of-war radius, but it's rendered in grayscale until it reaches the heroes' range.

### Social Deception (*Among Us* / *Stick Scholars* style)
- Players exist in a building that needs dexterity (and possibly other) tasks completed.
- **Task difficulty** is set by how successfully people complete it (e.g. 95% success = easy, 65% = medium), or it scales during the game (e.g. 95% → 22%).
- Certain tasks allow multiple tries to make them easier.

**2-player tasks**
- Traverse a parkour course in 200 seconds, with or without a death pit
- Defeat all enemies within a time limit
- Survive for *X* seconds
- Collectible hunt
- Duplicate / time-loop puzzles, like *We Were Here Tomorrow* or the flash game *The Company of Myself*

**3-player tasks**
- One player adds obstacles to the room (like *Ultimate Chicken Horse*) while the other two can't see them
- *Mount Your Friends 3D*–style: stack up to reach 10 m in the air

**1-player tasks**
- *10 Second Ninja*–style challenge with 4 attempts
- Prediction tasks where you watch other games being played and predict the live results (who wil win battle royale, )

**Voting**
- Players may get a chance to survive being voted out, like *Jackbox: Trivia Murder Party*.
- If a vote happens, the bottom two compete, but the one with more votes is at a disadvantage (e.g. one player a cub, …) *(idea unfinished)*

**Miscellaneous**
- Over-achieving can unlock abilities like a second jump, appendage propulsion, or anything else from ROTMG.

### ROTMG-Style (*Realm of the Mad God*)
- Classes deal damage by shooting, proximity, landing on top of enemies, or hitting them with momentum.
- Possible abilities:
  - Double jump
  - Wall jump
  - Appendage as a shield, can shield bash and use as hangglider
  - More health / speed / jump height
  - Heal self and nearby allies
  - Shooting from the appendage (shotgun, sniper, rifle, rpg, grenade, poison bomb, following javelin, cannon that can only shoot up like from *Roboquest* and grows like stone gauntlet in *Spellbreak*)
  - Shooting from the center of the screen
  - Butt stomp
  - Appendage rocket propulsion
  - Brief invincibility (rogue)
  - Air dash (and be able to cancel with jump/second jump to retain momentum)
  - Deploy drones like *Roboquest*'s engineer
  - Teleport back 3 seconds like *Overwatch*'s Tracer with high cooldown
  - Pogo stick
  - Appendage as a sword
  - Explode as a bomb
  - Laying timed land mines
  - Grapple, cancel-able
  - Duplicate yourself as a landmine, pause and control another one that get's set off with the planned path after you unpause
  - Gravity changer, send shot that changes gravity perpindicular to the object hit
  - Flail
- Regions are divided by affects games have. Like "You died" from *Elden Ring*, or lego dying sounds, or Odysseus cave troll
- Bosses: *XRA*

### Competitive Platforming (*Ultimate Chicken Horse* / *Panzerball*)
- Place platforms, spikes, lasers, jump pads, breakable floors

### Co-op Roguelik (*Risk of Rain 2*)
- Scaling on ROTMG abilities

### Golf
- You start behind a tee and can build up as much momentum as you want, but once you pass the tee you lose control until friction stops you.
- Subsequent shots are triggered once you pass through your old body.

### Super Monkey Ball
- If you fail enough, it says "Ready, get it over with" intead of "Ready, go"


### Infinite Treadmill
- Like *Panzerball*'s random mode

---

## Other Ideas

- Social media post of the top 100 runs of the day like *Swervle* ([example](https://www.instagram.com/reels/Dcerbm7sF4c/)).
- Have a running twitch stream showing the most successful person in a category.
- Record your own sound for when you die or emote. To get it approved, you have to review other players' sounds (or use AI moderation).
- Audio customization where a death sound is uploadable but only approvable by the public and to upload you have to review 10
- Different instrumentation/audio effects in different worlds.
- Have option where twich viewers can sub in for you.

---

## Infrastructure Plan

**Core stack:** Unity 6 (URP, New Input System, Cinemachine, PhysX), Photon Fusion 2 (networking), Photon Voice 2 (voice chat), Steamworks (accounts, friends, lobbies).

Pricing and free tiers change; verify before committing.

| Need | Immediate (your PC) | Cheap | Expensive (high performance) |
|---|---|---|---|
| **Game server** | Fusion Host/Server mode on your PC (Photon relay handles NAT, no port forwarding) | Headless Linux server build on a VPS (Hetzner, OVH) | Edgegap or AWS GameLift (autoscaling, multi-region) |
| **Matchmaking / connecting** | Steam lobbies + Photon free tier | Same; Photon paid tiers as you grow | Photon higher tiers / Enterprise |
| **Voice** | Photon Voice 2 (free tier) | Photon Voice paid tier | Same, scaled |
| **Backend API** (the only thing allowed to write to databases) | Small ASP.NET Core app on your PC | Same app on the VPS, or Supabase Edge Functions / Cloudflare Workers | AWS API Gateway + Lambda, or ECS containers |
| **Player progress** (saves, classes, unlocks) | SQLite behind the API | Supabase (Postgres) or Cloudflare D1 | DynamoDB (+ DAX), or Aurora Postgres |
| **Track records / leaderboards** | SQLite table | Steam Leaderboards (free, can attach a replay) or Upstash Redis | DynamoDB + ElastiCache Redis sorted sets |
| **Replay / ghost files** | Folder on disk | Cloudflare R2 (no egress fees) or Backblaze B2 | S3 + CloudFront |
| **Audio uploads** | Folder on disk | Cloudflare R2 | S3 + CloudFront |t
| **Audio review queue** (status, votes, reviewers) | SQLite table | Supabase Postgres table | DynamoDB + SQS + Lambda |
| **Audio moderation** | Manual review | Local Whisper transcription + free text-moderation API | Paid audio moderation (e.g. Hive) or AWS Transcribe + Comprehend |
| **Live leader stream to Twitch** | Spectator client + OBS on your PC | Same on a spare PC or cheap GPU rental (Vast.ai, Paperspace) | AWS EC2 GPU instance (G4/G5) with auto leader-switching |
| **Daily Instagram top runs** | Record with OBS, post manually | Scheduled replay render on your PC → ffmpeg → Instagram Graph API | Cloud GPU batch rendering |
| **Builds** | Build from the editor | GameCI on GitHub Actions | Unity Build Automation or a dedicated build machine |

### Architecture notes

- **The client never writes to a database directly.** All writes go through the backend API or the game server, so progress and records can't be forged.
- **Leader stream = spectator client, not screen capture.** A no-input Unity build joins the session (or plays a live transform feed for single-player runs) and points its camera at the leader; OBS/ffmpeg pushes that to Twitch.
- **Replays are recorded as transforms, not inputs.** PhysX is not deterministic, so inputs can't be replayed.
- **Postgres first, DynamoDB later.** Postgres is easier to query while the design is changing; move hot tables to DynamoDB/Redis only when scale requires it.
- **Suggested cheap stack:** Supabase + Cloudflare R2 + Steam Leaderboards + one VPS for game servers.

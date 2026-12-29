2026-12-29 - 3.2.0.1 - Crewcible with God Mod Companion

- **Fixed Crewcible startup with God Mod Companion.** VERMAXION uses GMC's live bundled BossMod Reborn backend and counts its discovery entry as the same provider. The conflict warning still applies when two combat backends are active.
- **Fixed missing `/rotation` command messages.** Startup and Crewcible cleanup issue rotation commands only when Rotation Solver Reborn is loaded and the command is registered.

2026-12-26 - 3.2.0.0 - Beastmaster Mini and dashboard

- **Updated Beastmaster Mini.** Run status and commands lead the window, with training progress and artwork below.
- **Updated Overview.** Dashboard groups related activity, progress, and actions into fewer rows.

2026-12-26 - 3.1.0.0 - Beastmaster combat setup

- **Updated combat setup.** Beastmaster points to God Mod Companion for its bundled combat backend.

2026-12-25 - 3.0.0.39 - Dependency update

- **Updated ECommons to 3.2.1.15.** The bundled dependency uses the current ClientStructs placeholder signature.

2026-12-24 - 3.0.0.38 - Item request handling

- **Added automatic item request hand-ins.** During VERMAXION runs, the plugin fills eligible Request slots and submits completed hand-ins. **Auto-fill and hand in requests** is on by default.

2026-12-22 - 3.0.0.37 - Free Company buff refill

- **Fixed Seal Sweetener II refills when other actions occupy stock slots.** VERMAXION now buys only what fits in the remaining slots and skips purchases when stock is full.

2026-12-18 - 3.0.0.36 - Chocobo Racing commencement and logout

- **Fixed daily Chocobo Racing auto-commence.** VERMAXION uses the Duty Finder’s Commence callback for its verified reward-bearing race, including when the confirmation appears before the native queue state updates.
- **Fixed Chocobo Racing repeatedly starting after logout.** The interrupted run ends, releases its YesAlready pause and leaves daily racing uncredited.

2026-12-14 - 3.0.0.35 - Localized Chocobo Racing

- **Fixed Target Pedigree race selection and tutorial prompts on translated clients.** VERMAXION reads the Sagolii Road label and racing tutorial text from the game, including on global clients using a Traditional Chinese text patch.

2026-12-12 - 3.0.0.34 - Chocobo Racing confirmation

- **Updated Chocobo Racing auto-commence.** After VERMAXION verifies a reward-bearing Random registration, it now recognizes its matching internal roulette ID in the duty confirmation.

2026-12-12 - 3.0.0.33 - XA Slave task status

- **Added a read-only task status IPC for XA Slave.** It reports the loaded VERMAXION version and the existing busy state, including relogs.

2026-12-12 - 3.0.0.32 - Dalamud compatibility

- **Updated Dalamud compatibility.** Rebuilt for Dalamud 15.0.4.3.

2026-12-09 - 3.0.0.31 - Daily Chocobo Racing

- **Fixed premature Chocobo Racing queue failure.** VERMAXION keeps waiting during the duty transition and gives a missing queue up to six minutes to resolve.

2026-12-07 - 3.0.0.30 - Daily Chocobo Racing

- **Fixed daily Chocobo Racing auto-commence.** VERMAXION confirms its own reward-bearing race and uses the native Commence button while YesAlready is paused.

2026-12-05 - 3.0.0.29 - Fishing and Seasonal Gear

- **Fixed Fishing Rod and Seasonal Gear equipment.** VERMAXION searches the correct inventory and Armoury Chest containers and requests an equip for the matching slot.

2026-12-04 - 3.0.0.28 - DTR commands

## Server info bar

- **Added DTR commands.** Use `/vmx dtron` or `/vmx dtroff` to show or hide this plugin's server info bar entry.

2026-12-01 - 3.0.0.27 - Chocobo racing

- Rank protection waits for the registered racing chocobo data, opening the Gold Saucer racing tab when needed. The rank test reads the same source.
- Always Race checks the reward-bearing Random race in Duty Finder and verifies the native queue, pop, and race result before counting a race.

2026-11-28 - 3.0.0.25 - Backdrop memory

- Release the previous backdrop while interface fonts reload. The selected backdrop returns when the window is ready.

2026-11-28 - 3.0.0.24 - UI memory

- Load interface fonts and glass resources when needed and release them when the interface closes.
- Keep all appearance modes, translations, and unattended tasks available.

2026-11-22 - 3.0.0.23 - Wrapped Gifts, Verminion and Settings

- **Added Wrapped Gift support.** Register Registrables opens eligible gifts from main inventory outside duties.
- **Added dashboard command tooltips.** Hover over a task to see its slash command when one is available.
- **Fixed Verminion weekly runs.** Start a weekly goal while a CPU campaign is unfinished. An active match finishes first, and cleared campaign stages are preserved.
- **Improved Settings responsiveness.** Task Order checks prerequisite blockers when expanded, and the task picker searches as you type while open.
- **Fixed duplicate settings saves.** FC Buff, Vendor Stock, Chocobo Racing and Nag Your Mom save once per edit when the first save succeeds.

2026-11-22 - 3.0.0.22 - Silver Chocobo Feathers

- **Added Silver Chocobo Feathers** as an optional task in Character Settings. Choose the highest gear tier or the highest tier an unlocked job can equip.
- **Added consecutive exchanges** that spend five feathers per distinct two-piece bundle and close the shop after the last purchase. Requires ADS 2.0.0.30 or newer.

2026-11-19 - 3.0.0.21 - Combat provider scope

- Allied Society (Beast Tribe) and daily and weekly Crewcible require God Mod Companion and either GodMod or BossModReborn.
- Crewcible uses the native controller supplied by God Mod Companion and the existing gearset switch.
- Other VERMAXION features can run without these plugins.
- If the provider becomes unavailable during an Allied Society or Crewcible run, stop the owned work and let the scheduled queue continue after cleanup.

2026-11-18 - 3.0.0.20 - Combat provider readiness and DTR tooltip

- Require a ready GodMod or God Mod Companion with BossModReborn for automation. Show the dependency blocker in the dashboard and automation status, and stop active work if the dependency becomes unavailable.
- Suspend active Choke-abo work delegated by VERMAXION if the combat provider becomes unavailable.
- Cancel a reload task waiting to dispatch after cleanup if the combat provider becomes unavailable. Its saved selection remains available for the next reload.
- On combat-provider loss, issue VNavmesh stops only from tasks with a recorded movement dispatch.
- Fix a missing-glyph error that could prevent VERMAXION windows from opening. The DTR display-mode tooltip now uses a circle supported by the UI font.

2026-11-17 - 3.0.0.19 - Bundled UI fonts

- **Fixed UI fonts:** Use bundled Selawik instead of Windows Segoe files, preserving font sizes, language merges, readiness checks and missing-glyph errors.

2026-11-15 - 3.0.0.18 - Calypso Island chores

- **Added Calypso Island chores:** Run workshop demand reading and agenda preparation, then selected exports, from Island Sanctuary or the existing task queue while already on the island.
- **Added Island completion tracking:** Follow Calypso's daily or weekly cycle per character and confirm supported results before recording them. Suggest mode remains a plan only; island travel and the other five chores remain visible, unavailable options.

2026-11-15 - 3.0.0.17 - AutoRetainer IPC integration

- **Updated AutoRetainer integration:** Use existing IPC for AutoRetainer character-selection data, venture readiness and gil-withdrawal settings.
- **Updated AutoRetainer status:** Read MultiMode state through its existing IPC.

2026-11-12 - 3.0.0.16 - Highlight contrast

- Add Highlight contrast (0–100%) to Appearance and Colour, defaulting to 50% when absent. Preserve saved zero and custom values.
- Use AethertekUI 0.3.2 for clearer controls and selection states while retaining palettes, native styling, opacity, language and existing plugin behavior.

2026-11-12 - 3.0.0.15 - Crewcible farming goals

- Add saved currency and Legendary board-rank achievement goals to manual and scheduled Beastmaster setups, with selectable rewards and target amounts. Currency targets use the held Faded or Bright Remnant of Resilience balance; achievement targets use permanent rank progress.
- Check progress after each completed board. Keep unavailable progress unconfirmed, retain the existing board allowance, and distinguish an exhausted allowance from reaching the target. Preserve manual Stop, team and loot choices, all five routes, and Standard weekly clears.
- Show targets and progress in all fifteen languages. Legendary goals repeat only the selected board; the all-five-board achievement does not automatically rotate boards.

2026-11-10 - 3.0.0.14 - Scheduled Crewcible job preparation

- Equip an existing usable Beastmaster gearset before scheduled daily or weekly Crewcible work, verify the switch and recheck entry requirements. Leave Beastmaster equipped afterwards.
- Show a clear blocked or failed task reason when Beastmaster or its saved gearset is unavailable, or the switch cannot be confirmed. Continue the remaining scheduled tasks without recording Crewcible completion.
- Preserve normal admission for characters already on Beastmaster, including those without a saved Beastmaster gearset.

2026-11-09 - 3.0.0.13 - Shared UI library update

- Update shared text controls and glass rendering to the reviewed AethertekUI 0.3.1 baseline.
- The shared-library rollout to other existing plugins is in progress.

2026-11-08 - 3.0.0.12 - Crucible replacement teams

- Recover with the best remaining registered lineup across all five boards in Degrees 1-3 after native encounter-catalog verification. Retain eligible planned survivors and fill vacant horns with the best remaining beasts. Preserve Standard selection, manual controls and existing ownership/KO rules.
- Require the observed native board to match the configured board before selecting a clear-fight setup.
- Keep replacement-team fights at their menu with update guidance when the loaded GMC setup lacks board capability metadata or does not describe a selected beast. This also preserves player-only attempts on supported GMC builds.

Validation: 119 focused selection regression cases passed with no failures or skips; the versioned Release build completed. Existing dependency/compiler warnings remain.

2026-11-04 - 3.0.0.10 - ADS repair destination selection (I734-I737)

- Offer Automatic and all seven cities for both NPC repair modes in fishing and Beastmaster settings. Preserve existing mode values, self/local behavior and saved defaults.
- Carry repair cities through manual, scheduled and weekly runs, character clones and copied defaults. Require the exact ADS capability before city-specific no-inn dispatch; unavailable support stops with update guidance.

2026-11-01 - Manual coffer opening (I719, unversioned)

- Add a manual coffer utility and ordinary inventory context action for native action-388 coffers. Open only the selected stack quantity, retain at least one free bag slot, and confirm each consumption before submitting another use.
- Share the same current-character admission and lifecycle checks across the UI/context action and framework-dispatched start/owned-stop/status IPC. Preserve FULL STOP, conflicting automation, logout and unload cleanup; keep request tokens in memory and out of public status.
- Add the utility's labels and status messages in all fifteen languages. No scheduled task, saved configuration or inventory disposal pipeline is added.

2026-11-01 - Register Registrables command (I716, unversioned)

- Add `/vmx reg` as a manual Register Registrables action using the current character's selected inventory or personal-list source and existing blocked-start feedback. Preserve scheduling, global enablement and the normal dashboard ownership/cleanup path.

2026-11-01 - Crucible active-path recovery (I723, unversioned)

- Detect twelve seconds without meaningful horizontal progress while an owned board path remains active. Stop through the existing ownership boundary, wait for readable idle path and query state, and retry the same unfinished action.
- Preserve arrival checks, route accounting, readiness and lifecycle cleanup, and the existing thirty-second stationary fallback. No jumps, skipped actions or board restarts.

2026-10-31 - Crucible continuation and navigation recovery (I715, unversioned)

- Release stale movement ownership when native navigation positively confirms both path and pathfinding are idle, allowing Continue and stationary recovery to submit the current waypoint again.
- Preserve the existing twelve-second ground-recovery window when a computed path has not produced arrival. Stop owned navigation after confirmed arrival, and recognize arrival promptly while an early retry is suppressed. Keep the thirty-second watchdog, movement thresholds, Pause/Stop, menus, settings snapshots, run accounting and training targets.

2026-10-31 - Verminion and VMX getting-started guide (unversioned)

- Add a quick start to the existing Minions & guide tab in all fifteen languages, covering the basic objective, prerequisites, deliberate Run actions, preview-only controls, Resume/Full Stop and common blocked-start reasons.
- Add a linked README walkthrough for the CPU campaign, mission replay, weekly and player goals, tournament/prize actions and their existing CPU fallback. Explain the WigglyQuest acquisition requirement, unchanged-goal Resume accounting and the distinction between canceled admissions and retained purchase/prize uncertainty.
- Keep the existing automation, scheduling, acquisition and result-accounting behavior. This is guidance for the current tool, including manual operation with the automatic-task master off.
- Restore damaged characters in the existing Verminion weekly summaries across affected languages, plus German player/tournament captions exposed by the guide's native checks.

2026-10-30 - Pas lineup-specific backup plans (3.0.0.5 unchanged)

- For Board1, difficulty3, final fight only, evaluate complete remaining teams using native rank, poison, HP, defensive Borrow, healing and add-damage capabilities. Keep three beasts whenever three usable entries remain; the complete documented trio still takes precedence.
- Read familiar roles from BMRV's native setup, including self-centred damaging specials. A known backup uses scripted preparation and its actual lineup's native CD plan, replacing the earlier generic adaptive mode. Preserve the existing context-free inside-duty resume behavior.
- Verification: all 516 Beastmaster tests pass, covering survivor combinations, complete-team capability choices and preparation/resume/revival. The matching BMRV Public/VIP packs pass 3,750 native checks. Both unchanged user build BATs complete successfully; VMX retains its five existing package/reader warnings. Live backup-clear acceptance remains pending.

2026-10-30 - Custom delivery startup and Verminion Full Stop (3.0.0.5 unchanged)

- Start delivery crafts through Artisan's IPC by clearing an idle stop request, verifying it cleared and submitting the exact recipe quantity once. Keep busy and cancellation checks; eligibility checks do not change Artisan.
- Cancel current Verminion work on Full Stop without leaving weekly automation paused. Ignore old saved stop flags for scheduling, preserve completed goals and unresolved purchases/admissions, and retain explicit review of exhausted attempt limits.
- Isolated Debug build and all 195 targeted custom-delivery/Verminion tests pass. No client deployment or live verification.

2026-10-30 - First Board difficulty3 final-fight continuation (3.0.0.5 unchanged)

- When Pas de Seul's documented trio is unavailable, retain its usable members and fill all three slots from the remaining living native team whenever possible. Prefer trained area attackers for lost Behemoth coverage, then native rank, health and attack stats. Do not use a smaller team while three usable beasts remain.
- Carry the selected remaining-team mode through the existing fight context and Continue/revival path. Use BMRV's existing adaptive familiar controller for that changed team without waiting for the missing beast's scripted preparation; preserve native mechanics and action permissions.
- Limit remaining-team replacement to First Board, difficulty3, Pas de Seul. Earlier fights' normal setups, other difficulties, other boards and available documented trios retain their existing behavior. No BMRV encounter, CD plan, persistent setting or BAT change.
- Allow normal Start to adopt an already-entered Crucible on every board and difficulty after reload. Use the actual entered board for catalog checks, avoid new-entry queue checks inside the duty, and use existing adaptive control when the old fight context is absent. The next fight menu restores its normal documented setup. Pending new entries still retain their outside-duty registration checks.
- Verification:515 Beastmaster cases pass, including all64 survivor combinations, public Start admission/readiness, context-free adoption in/out of combat on all five boards, production resume/revival control and subsequent scripted preparation. The unchanged `Z:\vmx.bat` build succeeds with zero errors/five existing package/reader warnings. A live substituted-team Pas clear remains unverified.

2026-10-30 - Reliable-clear elemental axe acquisition (3.0.0.5 unchanged)

- Prefer an offered, affordable missing elemental axe before optional healing supplies in Degrees1-3. Keep actual stock, user item blocks, duplicate prevention and inventory capacity checks.
- Reserve a Beast Gear slot for an axe in both shop and treasure choices. Required native route gear remains first priority and can use the last slot when both cannot fit. Missing stock still lets the existing visit finish; no item is assumed or awaited indefinitely.
- Isolated production/test builds succeed and all500 Beastmaster tests pass, including axe priority and last-slot/prerequisite cases. Existing package/reader/test-reflector warnings remain. No client deployment or live clear is claimed.

2026-10-30 - Full Stop and weekly Normal-run fixes (3.0.0.5)

- Stop current services, navigation and pending work without changing the saved master automation or retainerless-timer enable settings. Preserve existing task-specific stop/cleanup behavior.
- Always select Standard difficulty for weekly board clears, including saved nonstandard setups, restart and every subsequent board. Keep manual difficulty and other saved preferences unchanged.
- Explicitly select adaptive Standard familiar control or scripted ranked preparation for every combat activation. Require BMRVariantLoader 2.1.0.4 or later and its compatible controller acknowledgement so Standard runs do not wait for preparation that they never request; preserve suspension and ownership guards.

2026-10-29 - Shared appearance controls and Glasswork backgrounds (3.0.0.4)

- Add native styling and movement/resize lock controls in titlebars, Window appearance and /vmx or /vermaxion commands: style, style on, style off, lock and unlock (styling aliases are also accepted). Preserve existing native identities, profile storage, fonts and opacity/fade.
- Use the shared Glasswork renderer for selected structural backgrounds, with per-style blur preferences and 75% Frost enabled initially for Glassmorphism. Add Waves, all three Lights effects, Image mode and a native image picker; retain foreground and status fills.
- Preserve the actual popup owner's normal/faded glass opacity, including collapsed and reopened windows; keep one final foreground opacity application.
- Expose screenshot pause, initially off, in Colour and Transparency. Ship the adapter's Glasswork runtime libraries and MIT notice. Isolated verification and game visual acceptance are separate; no client deployment.

2026-10-29 - Delivery failure visibility and stables selection proof (included in 3.0.0.4)

- Surface the already captured idle custom-delivery refresh error in the task status, Run blocker and engine eligibility instead of hiding it behind unknown allowances. Retain all admission guards, generic unknown-data status when no exception exists, and current-character reset behavior; clear stale detail after a successful refresh. Translate the diagnostic prefix in all fifteen catalogs. This corrects error visibility, not the unconfirmed native cause of the reported blocked deliveries.
- Carry the freshly revalidated chocobo through the native feed picker using a single-use proof recorded only after a successful selection click. Reject missing or changed targets/proofs and changed feed stock before Reward; retain one-root plus same-bird cooldown receipts. Remove the unsupported requirement for the roster to stay visible during Reward. The supplied log isolates that preflight failure but does not identify its exact native subpredicate; live training acceptance remains pending.
- Validation: isolated production compilation succeeds with existing warnings. The combined functional checks pass 58 cases, and the final UI/status/stables selection run passes 54 cases. Native training acceptance and the specific manual custom-delivery blocker remain unverified.

2026-10-29 - Crewcible native item dispatch and optional protection (3.0.0.3 unchanged)

- Dispatch held Crucible items through the installed ClientStructs API with actual director, territory, inventory-slot, casting, animation-lock and queued-action checks. Remove the redundant custom signature hook. Refused local requests leave the existing item interval available.
- Accept optional Tome137 advice only from the owned active ready BMRV lease. During its actual unprotected later-buster window, prioritize an actually held usable Tome over reactive low-HP items; older providers safely omit this advice.
- Describe dispatch as a request and report consumption only after observing native inventory reduction. Reset the one pending observation with the existing menu state. Keep the existing item poll/request intervals, revival safeguards and single rotation-cancel behavior.
- Isolated production/test builds succeed and all 476 Beastmaster tests pass, including native slot/readiness rejection, optional-provider compatibility, actual menu priority and observed consumption. Existing package/reader/test-reflector warnings remain. No deployment or live-clear claim.

2026-10-29 - Teleport floor and PvP Throw activity (unversioned)

- Add a global teleport gil floor, initially 10,000; zero disables it. Check task admission and actual travel dispatch while preserving known local/free routes, pending results and separate purchase reserves. Skip routes with unreadable travel requirements below the floor.
- Allow Target Pedigree admission below the travel floor only when the existing native predicate confirms an owned race or queue to restore. Keep new race starts and saved pending flags subject to the travel floor.
- Let an owned PvP Throw match request one weak minion and move only its confirmed actor between home-side ground points. Preserve pre-existing units, native queue/capacity receipts, Stop, intentional losing and actual result accounting; winning combat remains separate.
- Isolated production/test builds passed with existing warnings, and 409 targeted integration tests passed, including an independent root rerun. Native travel and inactivity-penalty acceptance remain pending. Preserve the other session's commit/version work; no deployment is included.

2026-10-29 - Beastmaster native controller dependency diagnostics (3.0.0.2 unchanged)

- Identify missing or unloaded BMRVariantLoader before native combat/setup dispatch, and give install or enable guidance. A loaded provider must expose the required controller and setup endpoints; missing/incompatible IPC directs users to compatible BMRV/BossModReborn versions.
- Correct Beastmaster's outdated RSR setup instructions. Both movement providers use the native BMRV rotation; preserve lease ownership, Stop, protection and the single best-effort `/rotation cancel` per acquired lease. Other activities do not acquire a new dependency.
- Validation: isolated current-version production/test build succeeds; all 473 Beastmaster tests and eight native Supplies layout cases pass, zero failures/skips. Existing package/reader/test-reflector warnings remain. No deployment or live-clear claim.

2026-10-29 - Crewcible recovery, food and route supplies (3.0.0.1 unchanged)

- Keep native combat ownership active during an existing battle, including after revival, without requiring stale entry-menu context or restarting preparation. Preserve operator Stop, protection, target and provider safeguards.
- Refresh selected food at90 seconds or less whenever native item use is available, including during runs. Keep combat movement active while waiting. Confirm automatic use only from our accepted request, selected-quality stock consumption and increased Well Fed; pre-existing/manual food is reported separately. Update all15 existing translations.
- Use fresh inventory to choose Board3's supply branch and campsite recovery. Prioritize Potion Kits, useful axes and loaded-edition gear requirements; reserve required gear slots and wait when requirements are unread. Permit duplicate kits while respecting native capacity.
- Reserve Sand for the native first-wave/blade advice, use the actual owned target and retain native range, splash, stock and safety checks. Keep private encounter strategy in the private BMRV pack.
- Validation: isolated Debug build and478 targeted checks pass, including8 native Supplies layouts, branch/resume decisions, food/manual-use distinction and unread-gear waiting. Native BMRV integration and live acceptance remain separate; no deployment is claimed.

2026-10-28 - Owned Crewcible combat integration (current version unchanged)

- Resume movement during Sands revival protection before checking fight preparation; keep attacks withheld until the protection actually ends. The native controller reuses confirmed preparation for the same retained encounter instead of requesting out-of-combat preparation during combat.
- Remove the unsupported 60% player-HP entry cutoff that left the second tile waiting before beast selection. Retain readable living HP, the exact trained living trio and the existing available-stock healing policy before fight confirmation.
- Wait through the existing item-use interval before confirming a fight so an available heal can finish. Final Board1 correction validation passes446 Beastmaster tests; the exact unchanged `vmx.bat` builds successfully with five existing warnings and zero errors. Live recovery and clear acceptance remain pending.
- Replace the mandatory RSR Beastmaster dependency with a run-local lease on BMRV's owned BST rotation and native encounter plans. Both movement providers share the action controller. At first lease acquisition, attempt `/rotation cancel` once; continue if the command is unavailable or fails. Remove RSR runtime inspection, mode verification and restoration so loaded/absent/incompatible RSR cannot block native combat. Preserve native owner/provider checks, Stop/pause cleanup and movement while revival protection withholds attacks.
- Command-only follow-up validation:450/450 targeted tests pass, including exact command dispatch once per lease, unavailable/throwing command handlers, loaded RSR without readable runtime state, native cleanup/restart ownership and8 Supplies layouts. Version stays3.0.0.0; existing dependency/reader/test-host warnings remain. Live run acceptance is separate.
- The user-requested unchanged `vmx.bat` completed the command-only correction build with exit0, five existing warnings and zero errors. No board was dispatched; live reliable-clear acceptance remains user-controlled.
- Cancel route-owned autoattacks before action holds and release; recover when autoattacks were externally disabled on an unchanged valid target. Require known living selected familiar HP and an adequate pre-fight player HP reserve; healer identity alone no longer claims fight readiness.
- Fit stacked Supplies cards within the available body height so food, extraction and camp/item controls remain discoverable. Preserve food-shortage warnings, repair/extraction ownership and checkbox-only tests.
- Force the native catalog roster and each resolved battle's exact trio for degrees1-3. Prepare after arena arrival before targeting/autoattacks; honor native attack permission for ordinary and neutral mechanic actors. Hand staged movement between Minerva and BMR only after the departing owner confirms its actual stop.
- Reject ranking-checkbox tests when Third Degree is locked; a test reports success only after independent native checked-state confirmation. Preserve ordinary runs' existing Standard fallback and the stop-before-entry test boundary.
- Follow the documented master routes through left Morbol and central Drake, using native arena-entry recovery. Read required passive gear from fresh native ownership before the corresponding fight. Damage items require BMRV's current permission and allowed target in addition to available stock; healing/status items retain their earlier priority. Final isolated Debug validation passes450/450 targeted cases, including8 Supplies layouts. Product version remains3.0.0.0; user-controlled normal builds, reloads and live clears remain separate acceptance. Neither build BAT was edited or executed in this follow-up.
- Latest isolated Debug3.0.0.0 build and focused validation pass 445 cases (437 Beastmaster and 8 native Supplies layout cases), zero failures/skips, with 5 existing build warnings. Supplies checks cover 1120x880 and 480x480, both densities and scales 1/1.5, card visibility, food/extraction/camp controls and nested table scrolling. The offline body reserves 150 scaled pixels for the shell and uses fallback item captions; full shell/game/GPU acceptance remains separate. Native BMRV bridge and live reliable-clear acceptance remain separate checks. No watched VMX output, reload, BAT or live run was dispatched.
- Later user-authorized handoff: exact vmx.bat rebuild succeeded at version3.0.0.0 with the same five existing warnings and no errors. Exact bmrhehe.bat also completed both editions, supplying the documented Board1 D3 roster and sequence through the existing native setup provider. No live run was dispatched; loaded-image and clear acceptance remain user-controlled.

2026-10-27 - Optional Minerva combat provider (2.2.1.8)

- Add RSR + Minerva as an optional Beastmaster combat provider in Run's shared options, retaining RSR + BossModReborn as the default. Preserve the selection through manual, scheduled and weekly settings; edits apply to the next plan without replacing the current run's provider.
- Use Minerva's protected movement ownership with the existing RSR Beastmaster rotation. Suspend movement and gaze turning for navigation/pause, retain failed stop confirmations, and restore original Minerva settings plus RSR mode and opaque overrides on release. Preserve unresolved ownership across provider replacement and changed-character restarts.
- Respect Minerva's forced, preferred, forbidden and ordinary targets without mistaking an empty priority list for a completed fight. Retain movement while attacks are withheld for encounter restrictions. Add translated selector/help and provider statuses across all fifteen catalogs without a Minerva assembly or package dependency.
- Share the existing RSR runtime helpers and the small run-local lifecycle contract while retaining the existing BossModReborn validation, targeting and restoration policy.
- Validation: Release build and all 320 Beastmaster regressions pass. All fifteen compiled catalogs and 120 native saved provider selections pass at narrow width, both densities and two scales, retaining active snapshots and other profiles. The local package contains matching plugin/core/adapter DLLs without Minerva or host libraries; game acceptance remains pending.

2026-10-27 - Additional appearance materials (2.2.1.7)

- Add Glassmorphism, Spatial and Cyberpunk alongside Auto, Picker and LCARS across all nine owners, native popups and font-status windows. Preserve existing actions, task/account scopes, native identities and font sizes in both densities.
- Add independent material palettes, individual and palette resets, four LCARS colour roles, and Glass animation speed plus three independently resettable wave colours. Resetting the Glass palette retains its waves; Auto resets to VERMAXION's original accent.
- Keep LCARS selection captions readable for custom bar colours, including hover and active states. Retain the existing global appearance storage and all fifteen translation catalogs.
- Preserve complete selectable captions, including descenders, within their existing native item bounds without changing row geometry, fonts or identities.
- Measure task-order lane actions from their translated captions so the existing move buttons fit at both densities and scales.
- Keep legacy status text readable on Spatial's light surfaces through the selected text colour, and use chamfered Cyberpunk tabs and panel frames while retaining native tab identities and actions.
2026-10-27 - Protect Crewcible revival and prepare supplies

- Keep BMR dodging while Transcendent revival protection is active; withhold RSR attacks, native autoattacks and ephemeral items until it ends. Restore the ordinary combat path afterward and retain the existing Stop restoration.
- Prioritize Geshunpest for the recorded 21-second player HP-absorption effect, with Bat third when available. Preserve forced board rosters/rank prerequisites for degrees 1–3; this is a reliable-clear candidate awaiting live acceptance.
- Add optional inventory food with exact HQ/NQ selection. Refresh Well Fed at 90 seconds or less before entry and on a safe board walkway between fights; use bounded readback, warn and continue when food is unavailable or unusable. Arena handling and revival protection take priority over supplies.
- Add default-on ADS materia extraction before each board, using the existing utility lease and fresh completion status. Stop cancels only the matching owned task. Checkbox-only tests bypass repair, extraction, food and team setup and continue to stop before entry.
- Repair encoding loss in the added Crewcible translations and restore the two degree-range resource keys to their actual C# spelling across all fifteen locales.
- Validation: the isolated Debug/x64 Beastmaster filter passes 355 cases with zero failed/skipped, including all-five-board route boundaries, unsafe supply exclusions, pending-food timeout/resume, revival hold/resume and checkbox-only behavior. All 35,325 compiled catalog keys/values and 225 supply values match source; 585 added entries pass UTF-8/key/placeholder checks. Existing package/reader/test-reflector warnings remain; version stays 2.2.1.6. No watched build, reload or live scenario was dispatched; native food/extraction, all-five checkbox/entry paths and full clears remain unverified.

2026-10-27 - Keep checkbox tests independent of registered teams

- Open the requested board and select Third Degree without scanning beast ranks, changing the registered roster or waiting for a clear-ready team. A Second Board checkbox test had failed during unnecessary familiar changes before reaching the checkbox. Preserve forced reliable-clear teams and entry validation for actual runs.
- Let actual team additions wait within the existing five-second readiness limit when the bestiary is temporarily unavailable between selections. Preserve failure on expiry; log the failed setup step and pending count.
- Retain checkbox readback and the stop-before-entry boundary. Isolated Debug/x64 validation passed all 311 Beastmaster tests with zero failures/skips, including sequential native board switching, preserved ordinary team checks and transient-readiness expiry. No watched build or reload while the user runs ten First Board attempts; version remains 2.2.1.6.

2026-10-27 - Stop ranking-checkbox tests before entry

- Correct the five board tests, which previously entered the full run flow. Each now stops at the ranking checkbox regardless of checkbox success; preparation failures also stop without automatic run recovery.
- Wrap registered checkbox input in the native UI dispatch context and restore its previous state. The game requires this context to forward ButtonClick to the owning window; direct component input alone could change checked state without updating the entry choice. Keep later native readback and two checked updates before ordinary ranked entry.
- Clarify checkbox-only scope and outcomes in all fifteen catalogs. Release version remains 2.2.1.6. Final isolated Debug/x64 validation: 308 Beastmaster tests passed, zero failed/skipped; all 90 new compiled values match the fifteen source catalogs. Watched-output rebuild/reload and visible native acceptance remain pending; the previously loaded test buttons remain unsafe to use.

2026-10-27 - Dedicated Crewcible movement and compulsory clear teams

- Inject the movement-only VERMAXION - Crewcible preset through existing BMR IPC, with a soft melee-uptime goal, Pathfind, Any range and Medium cushion. Preserve other presets and restore the previous active selection on Stop. Reject unsafe or ambiguous stored movement options.
- Degrees 1–3 enforce the board-specific roster and battlehorn picks, ignoring custom choices, editable priorities, caps, exclusions and kin filters. Use the existing board compositions as the initial clear baseline, led by Vulture/Bat/Colibri; keep HP-absorption support among survivors. Required beasts must meet the board's rank sync. Missing prerequisites or an unsafe fighting trio hold entry/fight; training remains Standard-only.
- Show the required team as fixed in manual/scheduled setup and disable custom membership and fight-pick switches for higher degrees. Add no optimization selector. Existing Standard choices remain available. Unowned higher-degree entry/duty adoption is blocked so the roster can be verified before entry; owned continuations remain supported.
- Translate controls, prerequisites and preset diagnostics in all fifteen catalogs. Both current-source Debug/x64 runs passed all 299 Beastmaster cases; 285 changed compiled resource values match source. Native preset injection, roster quality and reliable live clears remain unverified. No private RSR implementation or Arch Demon encounter change is included.

2026-10-27 - Ranked Crewcible entry and board test controls

- Add a saved Ranked entry option, enabled by default and applied only to Third Degree. Preserve it in manual, scheduled and weekly setups. When disabled, leave the game's checkbox unchanged.
- Let difficulty selection settle before challenge confirmation. For ranked entries, identify the localized native ranking checkbox, dispatch its registered component MouseDown/MouseClick input once and read its native checked state on a later update before confirming. The initial live attempt bypassed this component path and failed; remove the manual visual-state write that could falsely acknowledge it. Missing, disabled or ambiguous controls hold entry through the existing registration lifecycle.
- Add five ranking-checkbox tests beside the main window's existing test controls. Force Third Degree and ranking ON in a test-local settings copy. Stop after checkbox input/readback, leaving registration visible; never submit Challenge, accept an entry prompt, create an entry attempt, count a result, repeat runs or execute a completion command. Preserve saved manual/scheduled setups and ordinary Start behavior. Existing active-work, duty, queue and unlock guards still apply.
- Translate the new controls and statuses in all fifteen existing catalogs. Validation: Debug/x64 builds and all 285 Beastmaster cases passed, including persistence/copy/test-setup cases and ten native-input/acknowledgement cases. All 135 added compiled resource values match source. Account 1 loaded the corrected DLL with marker vmx-crewcible-ranked-input-20261027-1; native checkbox acceptance, repeated entries and fight acceptance remain pending.

2026-10-26 - Remove Crewcible status-text regex timeouts

- Replace four short-timeout numeric status matches with native character matching. Retain the existing translated messages, captured number text and opaque provider details.
- Validation: Debug/x64 plugin build and all 89 Beastmaster lifecycle cases passed, including the new 15-language numeric-format and bounded long-input checks. Game/relog acceptance remains pending.

2026-10-25 - Supply the missing Beastmaster movement preset

- Create the bundled movement-only `passive - melee` preset through BossMod IPC when it is missing, so Beastmaster does not depend on FrenRider having installed it first. Preserve existing presets, read back the stored copy and retain the current validation and combat-state restoration.
- Validation: the new missing-preset case reproduces the reported error against the original production class; all 24 isolated combat tests pass with the fix. The bundled JSON matches FrenRider's preset. Full Dalamud build and in-game acceptance remain unverified.

2026-10-24 - Resume stationary Crewcible runs

- Reuse the existing Resume path after 30 continuous seconds without XYZ movement outside combat during an active, unpaused Crucible run. Reset timing on movement, combat, pause, run transitions, or loss of character/duty context; retain the current run and pending menu ownership.
- Validation: isolated Debug compilation and all 242 focused Beastmaster cases passed, including 24 new stationary-recovery cases. Native game acceptance remains pending.

2026-10-23 - Approved LCARS appearance

- Add LCARS after Auto and Picker through the existing shared appearance path. Retain Main task/account scope, all nine windows, the separate Beastmaster Mini, native action IDs, privacy controls and conditional run gates; add segmented rails, framed panels/headings and outlined controls.
- Share one saved default-muted UI tone preference between Settings, Main and titlebar speakers, with a single-cue preview and owned playback cleanup. Preserve Picker RGB and all fifteen locales. Pin the published AethertekUI baseline without changing version 2.2.1.1.
- Offline Debug/Release builds passed with five existing package/reader warnings. All 30 focused UI/native/configuration cases passed, with two final callback cases passing again after translated-width refinement. Whole-window locale/layout, game/GPU and audible-device acceptance remain separate.

2026-10-23 - Preserve Verminion admissions and manual acquisition

- Wait for the player Finder checkbox to become ready before consuming its single action. Dispatch the exact rendered checkbox row through the native tree-list API, so background selection does not depend on an existing mouse hover; do not set only the visual check. Preserve plain-button behavior, exact native duty, sole selection and saved admission checks before Join. Client5 verified exact Non-RP selection without hover context, one saved admission and Join, owned queue cancellation and native idle restoration. No opponent matched during the six-minute window; combat and result acceptance remain open.
- Repair Stage 24 ground-warning observation for the current client using validated director/setter and effect-type addresses. Reject unsupported native images before admission and keep unreadable existing warnings unknown after reload; preserve ownership guards, campaign progress and result accounting. Client5 freshly verified the complete CPU stages 1-24 campaign, including Stage 24 circle/tower handling, add focus, Victory, single result credit and normal exit.
- Preserve the main army's recorded boss rotation when sending replacement waves, so reinforcements cannot erase a pending turn correction during rear pursuit. Update rotation together with its order time, destination and target.
- Cancel only an optional reinforcement or player reorder when its group, selection or destination cannot be framed, keeping the owned admission, existing attacks and native result observation active. Mandatory opening and failed input dispatch remain strict. Client5 reproduced the framing limit after a Stage 2 reload; that match's outcome is unknown and uncredited, with the verified 24-stage clear mask retained. The optional-framing cancellation event remains unverified live.
- Let manual minion acquisition release only an unstarted VERMAXION Before-AR login gate, then recheck character registration, actual automation ownership and AutoRetainer readiness. Active work, enabled or unreadable multi mode, foreign suppression and unresolved suppression recovery still block the handoff.
- Preserve saved CPU admissions across native entry intros and reload, waiting for battlefield readiness before controls or result credit. Keep tutorial prompt tracking and pending summons intact, including entry intros that outlast the ordinary admission timeout.
- Let the selected reload action observe a matching saved CPU admission during an occupied native entry intro. Require the registered, loaded pinned character and current account/profile, coherent saved admission and exact duty/territory. Preserve setup/active-battle behavior and strict control/result identity. Client5 reloaded during the native Stage 2 entry intro, resumed the same saved admission and credited one observed Victory. Dispatch through the occupied-intro branch remains unverified.
- Extend registered FULL STOP after reload to coherent saved CPU admissions, including campaign and mission replay metadata. Ordinary cleanup cannot adopt a saved owner; counters, clears and spending remain unchanged by cancellation. Native CPU FULL STOP during the entry intro remains unverified.
- Client5 reproduced the old manual acquisition refusal at the unstarted login gate. After the repair it released that gate, reserved the six remaining Hildibrand quests and submitted the exact current quest/sequence once; Questionable accepted the request. Seven additional CPU FULL STOP production cases passed with the full 166-case lifecycle filter.
- Translate the CPU entry-intro status in all fifteen existing catalogs.
- Keep the saved player admission through native duty entry and its intro, including Resume before battlefield controls become ready. If a player queue disappears with uncertain entry, stop without discarding its saved admission or replaying Join. FULL STOP can still cancel that admission after engine cleanup.
- Let explicit FULL STOP cancel a saved player admission after reload before Resume, using the registered live character and exact current profile. Ordinary cleanup cannot adopt an admission; native withdrawal still requires the matching queue.
- Observe friendly player-battle spawns before camera, selection and movement work. A minion that spawns and dies during an order now satisfies its pending summon request instead of blocking later reinforcement. Keep the admitted Win/Throw behavior, side identification and reload baseline unchanged.
- Translate the saved-admission retention, player-duty intro and vanished-queue status messages in all fifteen catalogs, including their explicit Resume/FULL STOP and no-credit instructions. All 45 added entries passed strict UTF-8/XML, unique-key and nonempty-value checks, and their translated values were verified in the compiled client build.
- Block new Verminion player matchmaking while Duty Finder's Unrestricted Party option is enabled, explaining how to turn it off before Join. Preserve the user's preference, strict duty selection and existing admission/result guards. Translate the message in all fifteen catalogs.
- Validation: all 166 focused Verminion lifecycle cases passed, including seven production-path entry cases and extended cancellation coverage. Client5 verified the native prerequisite rejection without Join, Non-RP/RP queue continuity across reload without another Join, and owned cancellation. Direct FULL STOP from a freshly reloaded service with no runtime owner or prior Resume cleared the saved Non-RP admission, withdrew its matching queue and preserved counters.
- Live RP acceptance: the repaired entry retained its admission until battlefield readiness. Try to win summoned, moved and reinforced friendly minions, then credited one observed defeat and exited normally. Throw completed with zero summons or orders, zero friendly minions at the native result, one observed defeat credit and normal exit. An abandoned admission was not reconstructed or credited.
- Background RP acceptance: client5 issued summon requests and moved friendly minions with the game unfocused. A later RP battle survived one deliberate reload after friendly deployment: the same saved admission resumed, background movement and reinforcement continued, and one observed defeat was credited at 18:29:57, leaving 20 weekly matches and 14 wins. Normal result exit followed at 18:30:01.
- Test cleanup restored and verified client5's original paused campaign settings, global enablement, native Finder preference and borrowed foreground focus. Current progress, run metadata, receipts and spending were preserved.
- Native RP interception targeting is verified: a projected order matched a live enemy 2.08 metres from a surviving friendly stone, and the selected friendly unit advanced toward it. This establishes defensive target selection and movement; damage, a kill or successful protection of that stone was not established.
- Non-RP combat and actual tournament acceptance remain unverified.

2026-10-22 - Read AutoRetainer state through IPC

- Read character selection, enabled-retainer equipment data, earliest venture times and collect-only state through supported AutoRetainer IPC. Validate the returned character and keep unavailable members distinct from observed false/empty/zero values.
- Read the additional-data configuration snapshot without creating missing retainer defaults. Retain existing narrow reflection writes where the published whole-record API cannot preserve their scope and persistence behavior. No new dependency, version or live-client change.
- Validation: Release/x64 plugin build and all 10 new IPC-read cases passed. The wider retainer filter passed 76/77; the remaining existing inn-parking source-text check resolves its hardcoded relative path incorrectly under x64 test output. No live provider/client acceptance is claimed.

2026-10-22 - Current WigglyQuest gathering and priority IPC

- Use WigglyQuest API 3's gather-only request/status/cancel calls instead of private gathering services. Let the provider own travel and updates; preserve inventory-total/collectability semantics, exact provider/character/request ownership, terminal stock checks and VERMAXION's native turn-in validation. An uncertain start cannot redispatch.
- Read priority persistence and the priority queue through supported IPC, use the current tuple-returning removal endpoint, and preserve pre-existing priorities and owned cleanup after uncertain mutations. Replace owned quest-stop commands with the supported Stop IPC.
- Retain provider-instance discovery only where the public API has no load identity. No version, deployment or live-client change.
- Validation: Release/x64 plugin compilation and all 56 focused IPC/stables/custom-delivery tests passed. Current-game/provider acceptance remains unverified.

2026-10-22 - Recognize Take All rejections with extra popup text

- Fuzzy-search localized rejection wording inside the full popup text, tolerating added text, line breaks and spacing. The previous matcher required conditional message sections that the sheet text reader omits.
- Preserve recovery of queued notices and parent loot closure, including its abandonment confirmation, before continuing the board. Skip only the rejected loot visit; later loot preferences and collection remain unchanged.
- Validation: all 233 focused Beastmaster/dependency tests passed, including a real encoded conditional-message regression exercising native OK and parent Close callbacks. Z:\vmx.bat completed successfully with zero errors and five existing warnings at unchanged version 2.2.0.8. The user subsequently confirmed the loot recovery worked in-game.

2026-10-22 - Continue Crewcible after a rejected Take All

- Recognize the game's localized Take All rejection, acknowledge its queued OK notices and close that loot window before continuing the current board. Handle notices already open on Start or reload without another Take All attempt.
- Skip remaining rewards only for the rejected loot visit. Preserve saved loot preferences and later loot visits, keep the existing close confirmation, and hold route progression until the notices and parent window settle.
- Validation: isolated Debug compilation and all 228 focused Beastmaster/dependency tests passed, including 13 new native-menu and localized-matching cases. All fifteen locale catalogs passed validation. The authorized Z:\vmx.bat shared build passed with zero errors and five existing warnings at version 2.2.0.8; actual client recovery remains awaiting acceptance.

2026-10-22 - Train every eligible bird in the selected stable (I628)

- Add All trainable to the existing per-character target selector without changing saved target values or defaults. Scan every page and include the personal bird once; train only ready, uncapped birds below rank 20 in that one stable.
- Revalidate exact owner, name, page and native row before feeding and accepting a receipt. Verify one inventory Krakka Root consumed plus the same bird's recognized minute cooldown before advancing. Keep trained/skipped/remaining counts transient; insufficient stock is partial, and uncertain receipts or changed identities stop further dispatch without replay.
- Keep optional inventory-broom cleaning, existing schedules, FULL STOP, estate/character safety and owned-window cleanup. Batch mode does not acquire onions or set a whole-stable hour cooldown. Partial and zero-trained visits do not stamp full training completion. Correct stale idle-start help and translate the new settings guidance.
- No version, deployment or live feeding change. Build/offline verification and native client acceptance are separate.

2026-10-22 - Separate manual Verminion runs from the weekly Challenge Log

- Start and continue the standalone CPU campaign, mission replays and player matches without opening or requiring weekly Challenge Log data. Explicit weekly runs also use their selected run and observed match results rather than blocking on a locked or unreadable log. Scheduled weekly tasks retain their existing progress inspection.
- Preserve campaign/mission/player selection, native prerequisites, roster checks, saved admissions, exact result credit and existing battle strategies. Client5 campaign and lifecycle acceptance is in progress; this entry does not claim runtime completion.
- Add separate, plainly labeled weekly CPU fight-to-win and passive/intentional-loss choices. New profiles default to fighting; saved legacy passive settings and admissions retain their numeric value and behavior. Only completed native matches satisfy the five-match goal.
- Add independent RP and Tournament player queue selection alongside Non-RP, preserving the selected queue and Win/Throw behavior in owned admissions and run results. Tournament player entry uses the existing Recordkeeper registration/prize path and reads fresh allowance before each match. Existing Master Tournament preparation remains separate from player Tournament battles.
- Identify active battles by native current content and its matching territory, rather than a retained queue notification. RP/tournament and lifecycle native acceptance remains in progress.
- Send tutorial healing/transfer orders to the gate's native ground position, consistent with the existing healing strategies. A tutorial instruction timeout releases controls while retaining a positively matched owned admission for Resume; FULL STOP and unrelated failures keep their existing cancellation semantics.
- Temporarily hide the tutorial notice alongside the other battlefield panels during owned input, restoring it through the existing release path. Client5 native replay passed background healing, gate transfer and Stage 1 victory, credited once, then automatically selected Stage 2. Remaining campaign and lifecycle acceptance is pending.
- Automatically acquire needed or explicitly requested missing Verminion minions without gil, MGP or Achievement Certificate purchase budgets, including existing profiles saved with zero caps. Remove the budget controls while preserving actual funds, the minimum gil balance, known single-item quotes, owned acquisitions, reservations and exact receipts. Keep cumulative spending visible as history.
- Keep an admitted CPU match's saved behavior and mission goal across reloads, and check the selected player queue when displaying completion or deciding whether another run is due. A finished Non-RP run no longer completes a newly selected RP or Tournament goal. Paused Verminion reloads also capture the native queue and battlefield without dispatching a run.
- Resolve player-battle minion and stone affiliation from the native minimap's relative friendly/enemy markers, so Try to win can control its own units from either side. Require matching stone objects and consistent evidence from both sides; release input while affiliation is unavailable. Preserve CPU strategies, local-relative HP counters and passive Throw behavior. Fresh opposite-side player combat acceptance remains pending matchmaking.
- Keep a standalone minion acquisition's stop-after-registration behavior when its exact purchase receipt is reconciled after ADS loses its operation identity.
- Write quest-acquisition prerequisite failures to the existing diagnostics as well as chat, so a rejected handoff has a durable reason in the normal client log.
- Use WigglyQuest IPC 3 priority, blacklist and stop controls for quest minion acquisition. Reject missing or ambiguous provider data, preserve unrelated stop settings, and remove only this acquisition's unchanged reward-completion stop. Retain ownership, saved dispatch and exact priority readbacks.
- Start a new, ready acquisition quest when WigglyQuest has no current selection instead of requiring its closed idle window to resolve priorities. Retain exact selection checks for accepted quests and reject unrelated selections before dispatch.
- Preserve the native Commence prompt during a Verminion reload only when its exact duty title and current queue match a saved CPU/player admission. Ordinary FULL STOP and cleanup of unrelated duties retain their existing behavior.
- Keep the native duty selected by OpenRegularDuty when preparing player matchmaking. A redundant click through the grouped Finder's rendered row index could select a different native duty; exact duty and sole-selection checks still guard Join. Capture the existing Finder diagnostics once when selection times out.
- Validation: all 152 focused Verminion cases passed, including the Commence cleanup, IPC 3 wire contracts and quest dispatch guards; all fifteen localization catalogs passed their affected checks. Client5 verified Stages 1-11, both weekly CPU behaviors, FULL STOP after a saved result, and an admitted CPU reload retaining its saved behavior despite changed editor settings. Non-RP queue admission, reload and owned withdrawal passed without result credit; RP battle controls and admitted behavior across reload are under live verification. Mammet's 2,400-gil purchase and registration passed; Zu's 10,000-MGP receipt and registration passed after a narrowly guarded test cleanup. Production ADS exchange cleanup, Gentleman prerequisites, the remaining campaign and player battle results are unfinished.

2026-10-22 - Add Island Sanctuary settings with deferred execution

- Add `/vmx is` and task/settings navigation to the native Island Run/Settings window, sharing existing appearance, localization and Full/Compact controls. Save independent per-character/account-default preferences: opt-in off, Weekly cadence with Daily/Manual choices, and seven selected chores.
- Preserve the approved route: arrive, workshop income and agenda at one stop, granary, main-building surplus sales, pasture, crops, then replenish only low seeds. Show unknown history and a construction-art placeholder. Run, Stop and Open Calypso remain disabled/TBD; no provider calls, visits, schedule or completion writes are implemented. Island remains configuration-only and outside engine dispatch.
- Correct the stale map-gathering regression to cover the existing Chocobo Racing, Beastmaster, Beastmaster weeklies, map-gathering default sequence and preserve custom-order migration; production ordering is unchanged.
- Validation: isolated Debug/x64 compilation passed with zero errors and five inherited warnings at unchanged version 2.2.0.1. All 72 focused tests passed, including actual saved-profile copying/persistence and native view interaction/layout in both densities at 520/1060 widths. All fifteen catalogs passed duplicate/placeholder checks; eight default-font CPU renders were inspected. The complete unchanged test assembly passed all 1,210 tests after using the repository-relative output depth required by nine source-reading tests; the fresh handoff rerun also passed all 72 focused tests. Game fonts, GPU appearance and Calypso execution remain untested.

2026-10-22 - Add read-only client inspection

- Render shaped Chocobo progress captions through the existing text renderer so Hindi displays correctly inside the native progress bar.
- Add `/vmx inspect`, using the existing diagnostics log to capture current engine/reload state, UI/font/window state, dependency availability, Chocobo settings and runtime, and Choke-abo's confirmed progression and offspring counts.
- Reuse Choke-abo's native inspection command when available. The saved Chocobo reload test also inspects before its pause guard, preserving the paused state while making its evidence available. Inspection does not save settings, stop or resume automation, or perform gameplay actions.
- Validation: the inspector main-source build passed with zero errors and five inherited warnings. The final isolated bundle passed with zero errors and one inherited dependency warning; all fifteen Chocobo UI locales passed 3,720 checks across 720 scenes and 60 native quantity edits, including complete progress-caption glyphs. Native inspection verified the fresh compiled marker, idle engine, loaded UI fonts, paused progression and four retained collections with no pending covering or receipt baseline.

2026-10-21 - Recover Crewcible training blocked by excluded unfinished beasts

- When training cannot prepare an entry team, temporarily allow owned, known-rank unfinished beasts excluded by the active priority list, then rebuild through the existing team setup. The selection error triggers recovery even after a fresh reload.
- Apply the change only to the current run after a valid team is calculated. Preserve saved exclusions, priority order, reserve flags, kin restrictions, target rank and ordinary team selection; retain the existing missing-only scan and three-familiar entry minimum.
- Validation: isolated Debug compilation and all 215 focused Beastmaster/dependency tests passed, including 15 new recovery/preservation cases and production-wrapper checks. The authorized Z:\vmx.bat build passed with zero errors and five existing warnings; Account 1 reload was verified. Native menu progression remains awaiting user acceptance.

2026-10-21 - Restore Second Master's Board forward-jump destinations

- Correct explicit forward jumps only on Second Master's Board so its branches reach their intended tile movements instead of skipping them and waiting for a fight at the wrong position. Preserve Boards 1-4, backward/absolute jumps, route conditions and the existing movement-readiness checks.
- Validation: isolated Debug compilation and all 200 focused tests passed, including 22 new branch, movement and preservation cases. All fifteen locale catalogs passed validation. The authorized shared Debug build also passed with zero errors and five inherited warnings; Account 1 reload was verified. Native board progression remains awaiting user acceptance.

2026-10-21 - Retain interrupted Crewcible map moves until arrival

- Recheck player readiness and loading restrictions before each map movement, retaining the current step through intro or loading interruptions.
- Advance a settled movement only after reaching its waypoint. If movement stops short, the same route step moves again automatically instead of waiting for a fight at the entrance or a later map position. Keep existing arena detection and BMR targeting behavior.
- Validation: isolated Debug build and 178 focused tests passed, including nine production-path route/lifecycle cases. Full same-instance batch restart still requires native acceptance.

2026-10-21 - Follow BMR encounter targeting throughout Crewcible

- Replace the nearest-enemy target lock on every Crucible board with BMR's existing highest-priority target selection, respecting its encounter target restrictions and shell/add priorities.
- Preserve automatic opening engagement before an encounter starts. When no eligible target exists, withhold RSR attacks and character autoattacks while BMR movement stays active; keep the encounter running and resume when BMR allows a target. Only advance after the enemies are gone and combat has ended.
- Guard the autoattack toggle so changing targets cannot turn active autoattacks off, and restore them after a temporary target restriction during combat. Keep the existing provider-state restoration and saved presets unchanged.
- Validation: all 169 focused Beastmaster/dependency tests passed. Isolated Debug compilation and the subsequently authorized Z:\vmx.bat shared Debug build passed with zero errors and five inherited warnings at unchanged version 2.1.0.2; existing diagnostics are present in all fifteen locales. Native encounter acceptance and Dreadwash interrupt execution remain separate.

2026-10-21 - Correct Beastmaster dependency detection

- Read the main-window dependency inventory directly from Dalamud's loaded plugins, fixing false missing BMR/RSR warnings caused by the incomplete scan list.
- Check native loaded state before inspecting combat-provider instances. Identify the affected provider and distinguish a missing plugin from loaded but unreadable runtime state, while preserving combat, rotation, preset and ownership checks. Translate the new diagnostic in all fifteen languages.
- Validation: isolated Debug compilation and all 166 focused Beastmaster/dependency tests passed; all fifteen catalogs parse without duplicate keys. The authorized Z:\vmx.bat build passed with zero errors and five inherited warnings at the unchanged version 2.1.0.1. Native task acceptance remains pending.

2026-10-20 - Independent UI colours

- Add Auto (default) and Picker in Colour and Settings, with independent Background, Controls and Text choices. Preserve the existing automatic palette, saved manual choices, native controls and unrelated settings. Translate the editor in every supported language.

2026-10-20 - Add eleven Crewcible beast priority templates

- Offer six Standard first-clear templates and five farming templates in Beasts > Beast priority list > Premade lists. Each farming template covers all four difficulties; Board 3 has separate Progression roster and Expanded roster first-clear choices.
- Selecting a template creates a uniquely named editable saved list. Keep Default, existing saved lists and the selection on opening unchanged. Preserve the approved order and existing exclusion/reserve flags, including beasts 43-50 excluded only in Board 3 Progression roster. Team selection, rank rules and run settings are unchanged.
- Translate the template captions in all fifteen languages. Isolated plugin/test compilation passed with zero errors; all 145 focused Beastmaster tests and fifteen locale catalogs passed. VERMAXION and test-project Debug files are unchanged. Native menu acceptance remains pending. No vmx.bat or client deployment.

2026-10-20 - Accept idle Verminion player Finder state (I615)

- Correct Non-RP duty 199 to territory 591; territory 506 belongs to CPU battles. The old metadata guard rejected every supported player entry. Match duty-completion observations to each CPU/player route's territory.
- Let both player activities open the Non-RP duty from an already visible idle Finder or retained idle selections. Clear idle selections through the native control, then verify the exact sole player duty before saving admission and requesting Join. Leave active queues untouched and explain the specific failed guard.
- Preserve the admission failure text after engine cleanup. Keep designated Throw players passive before rendering, camera, summons and battle controls; record the actual native result even when the opponent forfeits. Each character selects Win or Throw independently.
- Extend offline coverage to the compiled service's Throw dispatch alongside existing admission, reload, cancellation and result contracts. Native matchmaking acceptance remains separate.
- Validation: current published CFC sheets confirm all five CPU/player sample routes. Release compilation passed with zero errors and dependency/native-reader/test-stub warnings; 1,137 tests passed, including 66 Verminion cases. Excluded the unchanged task-order assertion that still expects map gathering immediately after Chocobo Racing despite the existing Beastmaster entries. No live match, client deployment or version change.

2026-10-20 - Give Crewcible beast names more room

- Replace the wide priority-table checkbox captions with E and R, sized to the checkbox and current font. Keep the full translated exclude/reserve meanings on both header and checkbox hovers.
- Preserve native table/control identities, list editing, saved flags, beast selection and automation behavior. Preset-list contents are being researched for separate review; no premades are added by this change.
- Validation: isolated compilation passed with zero errors and six inherited warnings at version 2.1.0.0; all fifteen catalogs retain the required hover keys. All 858 Debug files have unchanged metadata. Native rendering/hover acceptance is pending; no vmx.bat or client deployment.

2026-10-20 - Make Beastmaster weekly Run acquire Challenge Log data

- Supply the weekly reader with the host's actual character registration state, including while idle or logged out, so native weekly objectives can become available and old observations are invalidated.
- Use valid current native Loaded data without requiring VMX to observe an intermediate loading frame. If data is unavailable, weekly Run opens the native Challenge Log and retries every five seconds before choosing boards. Keep native completion flags, current-character/reset checks, selected boards, eligibility and Stop/Pause.
- Validation: 143 focused Beastmaster tests and 12 extracted host-updater checks passed. Isolated plugin build passed with zero errors and six inherited warnings at the unchanged version 2.1.0.0. All 858 Debug files have unchanged metadata. Native acceptance is pending; no vmx.bat or client deployment.

2026-10-19 - Retry idle Crewcible travel to Bentbranch

- Retry the existing Bentbranch travel command at the existing five-second interval while outside the destination, instead of treating one sent command as proof that travel started. Wait while the character is unavailable, occupied or animation-locked, or Lifestream is busy/unreadable.
- Preserve arrival handling, repair boundaries, Pause/Stop and owned travel cleanup. Remove only the obsolete one-time travel flag and its resets; keep version 2.0.0.17 and shared IPC behavior unchanged.
- Validation: 22 focused checks of the extracted production method passed with simulated dependencies; the original method reproduces the missed idle retry in the same fixture. Isolated plugin build passed with zero errors and six existing warning messages. Debug metadata for VMX and both UI projects is unchanged; native travel acceptance remains pending. No vmx.bat or client deployment this round.

2026-10-19 - Independent Verminion player activities (I609)

- Add saved PvP Try to win and Throw activities with a configurable verified-match goal, preserving existing CPU enum values and defaults. Use exact native Non-RP duty 199 with owned sole selection, one saved Join intent, ready/Commence, cancellation and reload reconciliation.
- Try to win deploys registered palette minions, reinforces within observed capacity, intercepts threats at friendly stones and attacks surviving enemy stones through existing verified native controls. Throw stays passive until an actual result; no combat, forfeit or anti-idle input.
- Credit only observed outcomes once, retain the admitted mode across editor changes/reload, and keep player results separate from CPU challenge clears and the five-match CPU participation goal. Update the existing activity editor and all fifteen catalogs. Live queue/tactics acceptance remains pending; no version or release change.

2026-10-19 - Align Verminion host references

- Update the two reload-observation host calls to the existing CurrentBattleDutyId helper after its rename, resolving the missing-member build errors.
- Validation: the authorized vmx.bat build completed with zero errors and five existing warnings after concurrent Verminion edits settled; both Debug DLL outputs retain version 2.0.0.17 and the Crewcible repair marker. ADS is a separate build and was not rebuilt by this script.

2026-10-19 - Crewcible repair configuration

- Add a per-character Repair tab with Self repair enabled by default below 75% durability. Choose Disabled, Self, NPC without inn, nearby NPC without teleport/inn, or NPC with inn; manual, scheduled and weekly runs share these settings while active runs retain their copied setup.
- Check equipped repairable gear before entry and between boards using the existing ADS repair integration. Let the selected repair finish before returning to Lauda; preserve open entry prompts, current-duty continuation, results, completion actions and the one-time stop request.
- Ignore non-repairable equipment such as soul crystals, retain genuinely broken gear and preserve self-repair durability above 100%. Confirm actual durability after ADS completion; unavailable or unsuccessful repairs remain visible in Crewcible and allow progression without a permanent halt or automatic switch to NPC repair.
- Keep repair activity in Crewcible full/mini status and translate the controls/messages in all fifteen languages. Preserve version 2.0.0.17; marker vmx-crewcible-repair-20261019-39. Native repair/travel/UI acceptance remains pending; no vmx.bat, shared Debug build or client action.
- Validation: all 128 focused Beastmaster tests and fifteen locale catalogs passed. The isolated plugin build passed with zero errors and six existing warnings; VERMAXION Debug output/intermediate metadata stayed unchanged.

2026-10-19 - Crewcible manual training target and clearer exclusions

- Choose a training target rank on the manual Run tab. It starts with the selected board's default, is saved per character, and resets to the new default when another board is selected. Selection, progress and completion use the chosen target; scheduled tasks retain their board-based targets and active runs retain their copied settings.
- Add the familiar egg symbol to the main-window Crewcible shortcut through the existing bot-button icon renderer.
- Clarify automatic-team exclusions and reserve fighters in all fifteen languages, including when reserves can fight. Preserve saved exclusion values and the existing supply-exclusion behavior.
- Keep version 2.0.0.17; marker vmx-crewcible-manual-target-wording-20261019-38. All 98 focused Beastmaster tests and fifteen locale catalogs passed. The isolated plugin build passed with zero errors and six existing warning messages. Debug output/intermediate files stayed unchanged; no vmx.bat, client copy or reload.

2026-10-18 - Keep Crewcible messages local and stop at board outcomes

- Suppress shared titlebar status while manual, paused, cleanup or scheduled Crewcible work owns the character. Full and mini Crewcible windows retain their dedicated status renderer.
- Remove Crewcible engine messages and handoff details from main-window Run/Cancel titlebar tooltips and the Runtime hover. Keep the main Runtime label generic during Crewcible work. Automation ownership, IPC status and task execution are unchanged.
- Rename the one-time action to Stop after current board. Deaths inside the duty keep the existing revival/retry flow and retain the request. Stop after a result and departure, or an observed departure from an entered board without a clear, including during recovery or an explicit Continue. Do not infer a death limit, grant clear credit or send a completion command for an uncleared exit.
- Give visible or already-observed results priority over a lingering native death state, preserving reward and Leave handling until departure. An unobserved result is reported as a board exit, without guessing its outcome.
- Preserve version 2.0.0.17; marker vmx-crewcible-board-outcome-titlebars-20261018-37. Final isolated build passed with zero errors and five inherited warnings; all fifteen locale catalogs and scoped whitespace checks passed; no vmx.bat, shared client build or reload.

2026-10-18 - Crewcible weekly board choices and completion actions

- Choose weekly boards per character in VMX Schedule. Defaults follow unlocked boards; explicit selections persist, and weekly entry, progress and completion use the selected boards while retaining native Challenge Log credit checks.
- Always leave the Crucible after ordinary runs finish. Replace the exit checkbox with an optional completion slash command, saved independently for manual and scheduled setups and dispatched once after confirmed departure. Scheduled completion must save successfully before dispatch.
- Keep VMX Schedule settings editable during a run. Saved edits apply to the next start; the current plan retains its copied settings and execution readiness checks.
- Keep detailed Beastmaster activity, weekly progress and task readiness in Crewcible; main VMX task rows show brief activity/cadence summaries. Put the live status first in full and mini views, outside the three-line scrolling box that could hide it.
- Add a one-time Stop after next wipe or clear action to full/mini run controls and titlebars. A wipe stops in duty; a clear collects rewards, exits and stops before another board. Cancelling, manual Stop, natural completion or a fresh run clears the request; ordinary Continue retains it. This operator stop does not send the completion command.
- Preserve version 2.0.0.17; compiled marker vmx-crewcible-weeklies-outcome-controls-20261018-35. All 110 focused tests and fifteen locale catalogs passed. Final isolated build succeeded with zero errors and five inherited warnings. No vmx.bat, shared client build, reload or live automation; native acceptance remains pending.

2026-10-18 - Remove automatic Crewcible halts and clarify run controls

- Delete identity-loss and profile-rebinding Stops. Missing native identity preserves the run until the same character is readable; explicit current-character Start can rebind its profile. Same-character Continue retains counts, observed results, pending confirmations and purchase progress.
- Remove standalone Crewcible AutoRetainer lease acquisition, release, busy probing and automatic ownership pauses. VMX scheduled tasks retain their existing AutoRetainer handling.
- Keep owned scheduled Crewcible tasks through timer/session gaps, parent-engine profile/logout cancellation, watchdog timeouts and engine exceptions, using existing five-second recovery without cancellation or queue advancement. Preserve deliberate Pause and completion handling; explicit rebinding refreshes existing scheduler ownership metadata.
- Use the same Start/Continue/Resume action in full/mini bodies and titlebars. Keep it visible on every tab, fold separate Resume into the primary action, and replace the titlebar triangle with a lightning bolt. Translate Continue across all fifteen catalogs.
- Preserve version 2.0.0.17; marker vmx-crewcible-remove-auto-halts-20261018-33. All 103 focused tests and fifteen-language locale checks passed. Strict isolated compilation succeeded with zero errors and five inherited warnings; candidate marker/version verified and shared Debug DLL unchanged. No vmx.bat, shared client build, reload or live automation; native acceptance remains pending.

2026-10-18 - Recheck Crewcible menus until native progression

- Replace permanent submitted-window address latches with the existing five-second pacing for treasure selection/close, Take All, loot close, shop close and campsite Return. Reacquire the live window and reread reward availability, ownership and enabled controls before deciding again; retain purchase-attempt tracking and completed team selections. Empty treasure, campsite and feeding observations use existing five-second native Close/Return recovery instead of returning indefinitely.
- Keep confirmation handling attached to the originating live menu, including delayed dialogs. Click enabled Yes with five-second pacing; remove the old three-second ownership cutoff and five-attempt No behavior. Confirmation submission also allows the parent time to settle. Stop clears intent, and Pause preserves remaining waits.
- Preserve once-only board-result recording, the fast missing-only rank scan, titlebar controls and version 2.0.0.17. All 103 focused tests passed, including reused-address, exact retry-boundary and pause coverage. Marker vmx-crewcible-menu-progress-20261018-32. Authorized vmx.bat restore/build succeeded with zero errors and five inherited warnings; shared DLL marker -32 and unchanged version verified. Native menu acceptance remains unverified.

2026-10-18 - Crewcible titlebar controls and readable run progress

- Add native Start/Stop titlebar actions to full and mini Crewcible windows, using the existing manual handlers. Retain body controls, shared appearance/Krangle actions, stable window identities and current titlebar-status preferences.
- Share run/board/phase status, completed-board totals, missing-scan progress, training targets/remaining beasts and existing weekly challenge data. Preserve final totals after Stop or completion; entry and scanning do not count as completed boards. Narrow titlebars shorten the visible caption to retain a numeric run counter; hover details retain the full window title and progress.
- Keep goal progress visible outside the scroll-limited status box. Translate nine new labels/templates in all fifteen catalogs and keep invalid/unknown ranks separate from trained beasts.
- Preserve version 2.0.0.17. All 102 focused tests and fifteen-language locale checks passed; isolated Debug/x64 build succeeded with zero errors and five inherited warnings. Native titlebar visual/click acceptance remains pending. Marker vmx-crewcible-titlebar-progress-20261018-30. No vmx.bat, shared client build, reload or automation dispatch.

2026-10-18 - Restore the original fast Crewcible rank scan

- Revert the automatic full-roster scanning introduced in -28, including its recovery and second-proof scan paths. Full Refresh remains an explicit manual action.
- Restore Lauda's Bestiary dialogue and the original missing-record queue. Accept matching details immediately, retaining its 500 ms retry and 1.5 second unread limit; preserve the current exact-team validation and avoid the upstream PetParty-pointer defect.
- Refresh ownership on an explicit outside-duty Start and run one missing-only pass. Automatic recovery retains that pass; completed training closes native registration and stops using known owned ranks rather than opening another full sweep. Preserve prior entry, result-exit and Stop fixes.
- Version remains 2.0.0.17; isolated DLL marker vmx-crewcible-revert-start-scan-20261018-29 verified. All 95 focused tests passed; isolated Debug/x64 build succeeded with zero errors and five inherited warnings. No client build, reload or restart was performed for this scan correction. Native fast-scan acceptance is pending.

2026-10-18 - Refresh Crewcible ownership and discover new trainees on Start (reverted)

- Refresh native beast ownership when Start begins or restarts registration outside duty, including after recovery. Automatic recovery retains its current roster; existing entry prompts, queues and entered boards continue from their native state.
- Read missing owned-beast ranks through the existing standalone bestiary before team selection. Share discovery with weekly preparation; retain partial-read details on the Beasts tab and allow a usable team to proceed without declaring unread beasts complete.
- When no known beast remains below the training target, resolve unknown ranks and verify the whole owned roster. Newly discovered trainees continue into registration; confirmed completion closes native registration and stops without entering another board. Close a team-context notebook before the standalone read.
- Keep invalid saved ranks from rejecting valid fresh observations. Preserve version 2.0.0.17. All 96 focused tests passed; authorized Z:\vmx.bat succeeded with zero errors and five inherited warnings. Shared Debug DLL marker vmx-crewcible-start-roster-20261018-28 verified. Native reload, new-catch selection and completed-target closure remain unverified.

2026-10-18 - Resume open Crewcible registration on Start

- Recognise Lauda's native registration screens as work already in progress. Allow their NPC interaction state through ordinary and weekly admission while retaining loaded-character, job, entry requirements, party, queue and competing-automation checks.
- Resume the existing board/team flow before attempting movement toward Lauda. Retain team reconciliation, conditional training-completion proof, prior confirmation handling and completed-board exit retries.
- When conditional training needs completion proof, close the existing registration and dialogue windows through their native close path before opening the standalone bestiary. Ordinary runs retain direct registration.
- Preserve version 2.0.0.17. All 95 focused tests passed. The requested Z:\vmx.bat restore/build succeeded with zero errors and five inherited warnings; the shared Debug DLL contains marker vmx-crewcible-resume-registration-20261018-27. Native reload and registration acceptance remain unverified.

2026-10-18 - Retry leaving a completed Crewcible board

- Remove the permanent result-window submission latch. Retain recorded results and reacquire the existing native Leave control every five seconds until departure is observed; a dispatched click no longer prevents another exit attempt.
- Handle a Yes/No opened by an owned result exit with the same five-second interval. Stop clears that exit intent, Pause retains its remaining wait, and disabling automatic exit still leaves the final board open as configured.
- Handle a completed result before lingering team, shop or fight menus can starve it, while preserving loot collection priority. Leave other native action submission latches unchanged.
- Account 1's 17:48:37 inspection confirms XBMResult was visible with automatic exit enabled in the saved manual setup. The capture has no result button IDs or enabled-state data, so the specific native click outcome remains unverified. All 95 existing focused tests passed. The isolated Debug/x64 build passed with zero errors and five inherited warnings; marker vmx-crewcible-result-exit-20261018-26. Version stays 2.0.0.17. Native exit acceptance remains pending; client builds remain user-owned.

2026-10-18 - Accept an already-open Crewcible board confirmation

- Recognise the complete board-entry question anywhere in the visible popup, ignoring case, Unicode whitespace and punctuation. Retain localized question matching and recognise the English question even when the text row is unavailable; unrelated confirmations keep their existing matching.
- Let ordinary Start adopt an already-open matching popup and click Yes immediately. Handle matching confirmations during entry before idle/combat readiness or another duty-pop window can block them. Use the native Yes helper and existing five-second retries; explicit Stop cancels rather than accepting entry.
- Leave an unowned board confirmation open during idle registration and disposal, so lifecycle cleanup cannot cancel it before Start adopts it. Owned work still receives its existing cleanup.
- Keep version 2.0.0.17. All 95 focused tests passed, including the new board-prompt behavioral regression. Final isolated Debug/x64 build passed with zero errors and five inherited warnings; compiled marker is vmx-crewcible-board-confirm-20261018-25. The user owns client builds; no shared output or client action performed. Live popup acceptance remains unverified.

2026-10-18 - Crewcible Start selects the logged-in character

- Recognise a loaded character during combat, casting and occupied game screens. Keep login, loaded identity, home world, content ID and zone-transition checks. Background registration retains its existing stability wait; an explicit Start resolves a valid identity immediately.
- Make Crewcible Start select the logged-in character's profile before launching its manual or scheduled setup, including weekly actions and the mini window. Browsing another saved profile no longer supplies execution settings or produces a false wrong-character block.
- Display the live character identity with the existing Krangle setting while registration settles. Avoid automatically selecting an arbitrary saved character during logged-in registration; preserve offline browsing and editing.
- Keep version 2.0.0.17. Isolated Debug/x64 build passed with zero errors and five inherited warnings; all 94 existing focused regressions passed. Reused captions validate in all fifteen catalogs. Shared output remains on -23; the staged -24 build has not been handed to clients, and native acceptance is pending.

2026-10-18 - Beastmaster native screen recovery

- Keep Start and Stop usable in the full and mini windows. Re-inspect an owned entry or already-entered board on Start, bypassing only Beastmaster's own active-work blockers and reusing its existing suppression ownership.
- Replace terminal runtime failures with five-second recovery while preserving the selected plan. Recheck matching entry warnings and Commence every five seconds; manual Stop cancels the matching queue even after Commence, retries cancellation when needed and releases stale entry state after five seconds of observed native idle. Remove the obsolete pending-entry stopped message.
- Local validation: 94 focused regressions passed; the isolated Debug build passes with zero errors and five inherited warnings. Shared-client handoff and native acceptance remain pending.
- Guard Beastmaster native field bounds, types and list counts before reading team, bestiary, item, shop, treasure and result data. Temporary missing data no longer becomes a fatal out-of-range run failure.
- Allow five seconds for incomplete screens, then reacquire the current window and use the established native recovery action where available. Keep submitted actions consumed while awaiting their native outcome; preserve team, queue and purchase checks.
- Let completed boards continue when fresh beast rank/EXP cannot be read. Preserve known ranks, clear unconfirmed current EXP/observation freshness, and require a successful full observation before claiming the training goal complete. Keep weekly credit verification unchanged.
- Save complete result observations before optional score/loot logging; missing optional details cannot block progression. Contain cleanup read failures without declaring restoration complete. Translate recovery messages in all fifteen locales. Version remains 2.0.0.17; native acceptance is pending.

2026-10-18 - Shared Krangle, Crewcible navigation and native roster readiness

- Use AethertekUI's standard Krangle titlebar action across VERMAXION windows, replacing the plugin's duplicate button. Retain the existing saved Krangle setting, localized On/Off tooltip and masking behavior. Version remains 2.0.0.17.
- Add Crewcible beside the main navigation buttons, opening the same screen as /vmx b. Keep wrapping and translate the brand label in all fifteen catalogs.
- Let Start open native registration when the ownership packet is still unavailable. Open the native team-picking bestiary once if needed to request ownership, wait within the existing team-setup lifecycle, then freeze ownership before selecting or changing the team. Missing early data no longer stops before the board opens.
- Request automatic full reads only when known owned ranks suggest the training target is met. Unknown membership or ranks proceed to native team observation; successful fresh full coverage is still required to confirm all-owned completion.
- Verification: shared library build/tests/consumer check passed (360 tests); VERMAXION build passed with five inherited warnings, 70 focused tests passed, and fifteen locale catalogs validate. Account 2 loaded marker vmx-crewcible-roster-ready-20261018-19 from the shared workspace DLL. Native Start and visual acceptance remain pending.

2026-10-18 - Beastmaster saved reload actions and weekly task display

- Keep saved Run##Beastmaster and Run##BeastmasterWeekly reload selections working after catalog integration. Resolve their dashboard rows without changing the saved selection or the existing manual action; new catalog selections keep their configured VMX task behavior.
- Classify five completed native weekly objectives as Complete in the dashboard. Keep unknown native credit distinct from completion.
- Stop sending positive entry confirmations after an observed user No, while retaining entry ownership until native cancellation settles.
- Preserve version 2.0.0.17. Debug build passes with zero errors/five inherited warnings; 69 focused tests and six existing dashboard classification cases pass. Native weekly provenance and Account 1 acceptance remain unverified. No deployment or client action.

2026-10-18 - Beastmaster direct startup and independent refresh

- Remove the mandatory whole-bestiary read from ordinary and weekly Start, repeat runs and registration. Use live ownership plus the ranks needed by the chosen team; an unrelated unread beast no longer blocks a legal team. Custom teams do not need ranks for unrelated beasts.
- Read the full frozen roster only when conditional training needs to confirm completion. Usable training teams proceed directly. Partial or old observations cannot finish the all-owned goal, and a zero-board check does not count as a completed board run.
- Repair Refresh beasts to wait for real page data and confirmed page changes, visit each page once and retain successfully read ranks and EXP. Report unread names/numbers and reasons, preserve previous observations and native notebook state, and keep refresh cleanup separate from run failure.
- Keep version 2.0.0.17, approved screens and fifty optimized splashes. Debug build passes with zero errors and five inherited warnings; all 67 focused tests pass. All fifteen locales validate. Account 1 native acceptance and weekly provenance remain unverified.

2026-10-18 - Beastmaster profiles, native task scheduling and beast refresh

- Give manual Run and VMX Schedule separate saved run setups for each character. Keep Beasts and Supplies shared, allow recorded characters to be viewed and edited offline, and warn before launching another character's automation.
- Add ordinary Crewcible and Weekly Challenge Log tasks to VMX's catalog, task order and dashboard. Task Settings opens the dedicated VMX Schedule tab. Support fixed runs or training all owned beasts to the selected board's rank-sync target, bounded by the configured boards per trigger.
- Add Refresh beasts and a lightweight ownership check when opening the full window outside duty. Explicitly read owned beasts' current ranks and EXP without changing their team or either saved run setup; keep unavailable and partially observed data distinct from confirmed progress.
- Automatically accept recognized board-entry warnings for the requested entry and reconcile explicit manual cancellation so Stop can release settled ownership.
- Add upper-right previous/next, Hide/Show and inline full-image controls, saving full and mini display preferences separately. Preserve fifty optimized runtime splashes and version 2.0.0.17.
- Move the run controls beneath the splash so Start, Pause, Resume, Stop, Mini view and FULL STOP stay near the top. Add a shared titlebar Krangle toggle and mask Beastmaster character/account display labels using the existing saved privacy setting.
- Keep an automatic ownership pause pending until owned movement settles and Resume actually succeeds; preserve an operator's Pause.
- Local validation: Debug build passes with five inherited warnings; 50 focused tests pass, and all fifteen locale catalogs have matching keys/placeholders. Native weekly character/reset freshness and in-game acceptance remain unresolved; no release or deployment is claimed.

2026-10-18 - Beastmaster mini window and fifty rotating splashes

- Add ten new splash illustrations, including five Solution Nine scenes, for fifty total. Keep full-quality originals in code review and runtime JPEGs below 500 KB each at their original dimensions.
- Change the splash every ten seconds and choose a different one whenever its window opens. Full and mini windows keep independent rotation state.
- Open a separate Beastmaster monitor with `/vmx b mini` or `/vmx beast mini`, or the full window's Mini view button. Show the current board, run, route and status with the same guarded Start, Pause, Resume, Stop and FULL STOP controls, plus a Full window button.
- Share AethertekUI appearance and compact settings, and translate the new labels in all fifteen catalogs. Opening either window starts no automation. Keep version 2.0.0.17; native UI acceptance remains pending.

2026-10-18 - Engage live Crucible enemies before the first pull

- Let nearby living, targetable hostiles and actual arena entry interrupt stale board movement/wait steps on every Crucible board. This fixes entering a fight before a board-arrival check completes, then remaining stuck with combat disabled.
- Select the nearby hostile and enable RSR plus BMR melee movement before the game marks the player in combat. Remove the three-yard centre-distance requirement and avoid repeatedly toggling auto-attack after a pull request is accepted.
- Keep the current encounter active through targetless phases and surviving enemies, then rejoin the route from the current board tile after victory. Preserve menus, pause, death/revival, Stop and version 2.0.0.17. Native acceptance remains pending.

2026-10-18 - Beastmaster Start takes control and resumes an entered board

- Fix Crucible stopping before its first action when RSR changes operating mode or has temporary IPC/targeting overrides. Start now takes control of the existing RSR/BMR runtime, sets the required combat or navigation state, and reasserts that state as the run progresses.
- Handle re-enabled BMR AI and changed movement presets automatically. Preserve the single pre-Start snapshot and restore its RSR mode, temporary overrides, AI state, follow target and preset on Stop or completion. Keep saved settings and version 2.0.0.17 unchanged.
- Reassert suspension during travel, registration, duty loading, board navigation, pause and revival. Cover forced takeover, provider drift and partial restoration failures with focused regression tests; native board acceptance remains pending.
- Allow Start during combat or native menus inside Crucible, use the current duty rather than the saved board choice, and resume from the current tile after its menus settle. In an arena, handle the current enemies and find the next route step after returning to the board; reused arenas do not identify board progress. Preserve branch instructions, existing entry preferences and the current familiar team.

2026-10-17 - Beastmaster automatic BMRAI handoff

- Allow Start while BMRAI is running. Clicking ordinary or weekly Start now snapshots and suspends BMRAI before travel, team setup or combat; availability checks only read state. Keep BMR loaded and use its movement-only passive melee preset with RSR during fights.
- Restore BMRAI's previous enabled state, follow target and manual rotation preset when the task ends, including after failed startup. Preserve an existing off state and retain unresolved restoration without overwriting a different follow target. Keep saved AI preferences and version 2.0.0.17 unchanged.

2026-10-17 - Beastmaster automatic loot

- Fix the loot reader throwing an out-of-range exception and stopping a run when the live loot window has fewer AtkValues than the copied layout expects. Use its native Take All button and enabled state instead, preserving the Loot switch and game-owned inventory limits.
- Handle loot before fight, shop or camp logic can pre-empt it. Wait for ready native controls, use their registered click event, and close once nothing can be collected. Local build verification only; native acceptance remains pending. Keep version 2.0.0.17.

2026-10-17 - Beastmaster combat providers and revival

- Pair RSR's Reborn Beastmaster rotation with BMR's existing movement-only passive - melee preset during Crucible fights. Validate both providers before entry and fight confirmation, keep BMRAI separate, and retain the user's saved settings and prior runtime state.
- Suspend combat control for board navigation, menus, death, Pause and results; restore it for a ready living player in the current fight, including after revival. Restore the prior provider state on task completion or Stop and retain ownership if restoration cannot be confirmed.
- Reset stale fight observations after death without skipping the current route step. Retarget surviving arena enemies before advancing, keep positioning available during targetless combat, and prevent overlap between BMR movement and board navigation. Cover ordinary and weekly runs, and guard the Misc Commands button while Beastmaster owns the character.
- Local build and focused regression verification only; live board acceptance and BMR's separate Black Eruption tracking issue remain open. Keep version 2.0.0.17.

2026-10-17 - Beastmaster release image optimization

- Reduce the forty runtime splash images from 109.37 MiB to 18.02 MiB (83.5% smaller) using the approved quality-90 JPEG settings at their original resolutions. Load and copy JPEGs in builds; retain full-quality PNG originals in the code review gallery.

2026-10-17 - Beastmaster weekly challenges and observed team setup

- Expand the Beastmaster splash set from ten to forty standalone illustrations, including exactly ten Solution Nine scenes and an even mix of mcvaxius, XA and both herders across the thirty additions. Include the full set in the runtime selection and local review gallery; keep a different splash per window open and a static image while open.
- Keep rank scans and additions pending until the native roster confirms the intended familiar. Respect full teams, preserve matching selections, remove only unwanted members during rebuilding, and verify the exact team before challenge. Wait for native window closure and stop on unconfirmed outcomes.
- Add a separate manual Beastmaster weekly challenge action to the native screen, dashboard and existing reload selection. Read all five native challenge entries, skip completed or ineligible boards, preserve ordinary run preferences, and require current-character/current-reset completion credit after a result and exit before advancing.
- Retain pending native entry ownership through Stop/FULL STOP. Match the exact board queue and popup, dispatch Commence or owned withdrawal once, and observe a receive-side withdrawal or entered board before releasing a pending entry. Identify board and Remove All confirmation prompts through localized game text; Stop can decline the owned unaccepted board prompt once and wait for dismissal. A matching withdrawal receipt also settles a submitted Commence. Unknown outcomes remain held. Keep fifteen locales and version 2.0.0.17; native callback, freshness and game acceptance remain unverified.

2026-10-17 - Crewcible entry requirements

- Show the selected board's required job/item level and the character's equipped item level in Beastmaster Run setup, using current game data.
- Block entry below either requirement before travel or familiar changes, and recheck during setup and before challenge. Preserve starting an already-entered matching board. Keep the release version unchanged.

2026-10-17 - Beastmaster screen and Crucible integration

- Open the dedicated Beastmaster screen with `/vmx b` or `/vmx beast`. Opening it does not start automation. Run, Beasts and Supplies share VERMAXION's AethertekUI appearance, language, compact mode and titlebar controls.
- Add the approved "The Crewcible" banner and ten splash illustrations. Choose a different illustration whenever the window opens and retain it while the window stays open, including tab changes.
- Add the complete Beastmaster-only Crucible backend, all five board routes, team modes and degree selection, familiar tracking, named beast/shop priorities, clipboard import/export, ordering, blocks, fixed healing behavior and board view. Keep global preferences separate from each character's learned familiar/team data.
- Reuse guarded manual actions and the existing next-reload testing selection. Update with windows closed, retain owned AutoRetainer/YesAlready protection, block competing automation, and stop on FULL STOP, character changes and unload.
- Correct reviewed entry, selection, camp, treasure and list-copy defects. Preserve positioned waits and local-arena battles, approach navigation, pause timing and idle bestiary learning. Resume approaching surviving enemies after revival, preserve a failed shop-close attempt for the next native-ready update, and prevent pausing stopped cleanup. No version bump, deployment or live-client verification accompanies this local implementation.

2026-10-17 - Collect and pause; scope the racing budget to reload testing

- Add a manual Collect and pause action in chocobo settings, the dashboard and `/vmx chocobo collect`. Collect one eligible offspring through the dedicated V3 operation, then retain the saved pause before another covering. Keep actual matches separate from collected rounds and preserve Stop/reload gates.
- Keep the progression pause saved throughout collection-only work so reload cannot turn it into ordinary covering. Pause/Stop cancels pending chocobo reload dispatch as well as active work, preserving the intentional cleanup pause used by a newly selected reload attempt.
- Allow the explicitly selected Collect and pause reload action through its own collection eligibility checks while the saved progression pause stays set; ordinary progression reloads still honor Stop.
- Explain rank-40 breeding-parent retirement separately from rank-50 pedigree progression, and clarify that selected colours must already occur on suitable G9 parents.
- Correct G9 counterpart guidance and translate breeding production, collection and pause status messages in every supported language.
- Restrict the saved six-hour racing budget to the selected character's Lazyparasite chocobo task in Debug builds. Ordinary user runs follow their configured race count or progression goal without a time cap, regardless of saved test consumption. Show test accounting only in the reload-testing window and retain consumed queue/racing time and the 09:00 UTC reset.

2026-10-16 - Confirmation popups without screen dimming (I576)

- Keep fishing-stock removal, the setup wizard, configuration actions and personal-list replacement in titled native popups without a full-screen dimmer. Preserve dialog IDs, validation, draft/cancel behavior, existing close controls and saved opacity. Dismissing a popup never applies its pending action.

2026-10-15 - Six-hour daily chocobo reload-testing budget

- Double the selected Lazyparasite test character's racing budget from three to six hours per server day, retaining time already used and the 09:00 UTC reset. Queue and racing activity count; breeding, feeding, travel and covering waits remain excluded.
- Keep the current test race safe at exhaustion and preserve Pause/Resume/Stop. This budget belongs to automated development testing; normal user runs have no racing time cap.

2026-10-14 - Inline settings subframes

- Preserve the native next-line origin after inline help text so subsequent settings stay at the subframe's left edge instead of shifting toward the right.
- Keep settings labels, editors and compact default/reset actions on one row when they fit the current subframe. Show inherited/override and apply-to-all details in the action tooltip, preserving existing save and confirmation paths.
- Keep fishing-stock numeric cells on their item row, share the editor and column minimum widths, and use a compact default-action column. Group fishing controls into Route, Stock, Repairs, Cleanup and Food, with headings translated in all fifteen catalogs.

2026-10-14 - Preserve fishing across ADS sale failures

- Keep the current voyage active when onboard selling fails. Surface ADS's rejection, settle only the matching sale and return to the saved fishing position instead of ending the run. Do not repeat a failed onboard sale on every full-inventory message; retain separate post-voyage selling and the existing setting.
- Recognize real fishing before placement recovery, retain its actual position/facing and yield after cast dispatch. Do not turn or abandon an actively fishing character. Settle onboard sale ownership before post-voyage cleanup.

2026-10-13 - Tight fishing-stock settings table (I563)

- Put each bait or food stock entry on one row with enablement, item, target, reorder point and default/override controls. Preserve existing values and copy actions for account defaults and characters, and move explanations to tooltips.
- Let a fitting table use its natural row height; bound the horizontal scrolling child to its catalog rows at narrow widths so later settings follow without an empty pane-sized gap.

2026-10-13 - Bound shared custom-delivery NPC approach (I564)

- Let the shared NPC approach yield at the live interaction range and recheck actor/menu readiness before repathing or jumping. Stop visibly after 30 seconds without approach or interaction progress, preserving cancellation and actor/dialog checks.
- Let vendor and delivery interactions own their approach instead of first requiring an exact waypoint behind counters. Keep rank-quest movement with its existing quest provider. Preserve item preparation and inventory checks.

2026-10-13 - Register framer's kits (I561)

- Include framer's kits in carried-item discovery and the registrable editor. Check their dedicated native unlock bitmap before using a kit, preserving already-unlocked handling and existing registration controls.

2026-10-13 - Current-game Stage 24 warning observation

- Retarget the Stage 24 ground-effect hook, director and VFX identity checks, and named VFX diagnostic reads to verified game 2026.10.06 addresses. Preserve native-call forwarding, slot and listener checks, the observation deadline and command holds while warning state is unreadable. Keep the release version unchanged.

2026-10-11 - Full Stop and unsolicited task starts

- Remove independent idle Mini Cactpot and stable starts. These tasks now require the configured AutoRetainer phases, the enabled account timer, or an explicit manual action.
- FULL STOP disables the existing global automation switch before cleanup so automatic work cannot restart after Stop, including after reload. Manual actions remain available; reload-test preparation preserves the master-switch choice. Keep the optional timer's five-second admission checks and current release version.

2026-10-11 - Culture-independent ADS timestamps (I538)

- Read ADS utility completion timestamps using the JSON timestamp contract so post-task cleanup retains the same UTC instant across system locales and calendars.

2026-10-11 - Native titlebar runtime status (I536)

- Show the current runtime state and task summary in native titlebars, including the pending-task count while the engine is active. Use packaged icons in Settings and existing auxiliary windows.
- Add default-on Show titlebar status and Detailed titlebar status controls in Appearance. Detailed off retains the concise state and available task count; hover retains the full activity and runtime summary. Preserve task ownership and save routes. No release version change.

2026-10-11 - Post-voyage cleanup handoff (I533)

- Wait for FrenRider's configured post-duty ADS desynthesis and ADS utility settlement before selling, then discard. Reuse existing item rules and toggles; do not start a second desynth action or change protected items, categories or stack limits.
- Retain stage feedback on the fishing status, including no observed discard work and unverified sales. Skip discard after an uncertain sale or failed desynthesis; stop the run if cleanup ownership cannot settle. Do not start return travel or resume fishing after a sale failure or unreadable/busy cleanup timeout; cancel only the owned sale. Keep release versions unchanged.
- Clarify AutoRetainer's NPC-selling prerequisite. Local checks do not establish live voyage or vendor success.

2026-10-11 - Native titlebar appearance shortcuts (I532)

- Add Language, Compact, Transparency and Colour to applicable native window titlebars through AethertekUI. Reuse current editors and save routes, retain main visibility preferences and grouped Settings, remove the moved body shortcuts and their unused spacing, and preserve existing action order, title clipping, motion, opacity and release versions.

2026-10-10 - Compact defaults and main appearance controls (I521)

- Apply Compact on once, with main Compact and Transparency controls hidden. Keep density, transparency and independent visibility choices in Appearance settings; preserve later choices, opacity, automation and unknown saved fields. Advance the release from 2.0.0.5 to 2.0.0.6.

2026-10-09 - Tight compact list grids (I503/I509)


- Use adjacent compact rows in personal registrables, import previews, fish targets and task-order lanes, retaining selection, movement, editing and explicit apply actions.

2026-10-09 - Separate XA Slave log-tools shortcut (I512)

- Add Open XA Slave log tools beside the existing manual support exporter when XA Slave is loaded. The new action opens Utility > XA Mods only; preserve the Copy / ZIP button, its handler and cap warning. No automatic cleanup, provider loading or settings changes.

2026-10-09 - Manual Dalamud support log export (I506)

- Add Copy / ZIP Dalamud log and Open Export Folder to the existing settings/support interface. At 100 MiB or above, warn that logging may have stopped and recent activity may be missing; require another explicit click to export. Exports stay local and can be shared or removed manually. Preserve saved settings and release versions.

2026-10-08 - Compact header density correction (I503)

- Reduce the compact icon and title so they are smaller than the regular header. Retain every control and action; game visual acceptance remains separate from source/build checks.

2026-10-08 - Dedicated Window appearance settings (I505)

- Move colour, language, compact mode and transparency controls into their own settings tab or sidebar page. Retain the existing controls, native IDs, saved preferences and actions; keep normal settings visible without an appearance block above them. Versions and client configuration are unchanged. Local build checks and game visual acceptance are recorded separately in the selected task checkpoint.

2026-10-08 - GitHub Actions shared-library repair

- Build against published AethertekUI main so current shared APIs are available. Retain repository-specific read-only SSH deploy keys, which do not expire, and disabled credential persistence. Publish library APIs before consumer changes.

# VERMAXION Changelog

## 2026-10-07 - Packaged image branding and operator guidance (I500/I497/I499)

- Use the existing packaged icon in Main branding and its titlebar with aspect-ratio fitting. Preserve native titlebar controls, saved geometry, motion and complete-window opacity.
- Refresh concise README guidance for appearance, focus fade, titlebar shortcuts and the existing fifteen language choices.
- Probe the optional Hindi menu caption once per existing font generation. Disable only that choice with an ASCII caption when unavailable; retain selected-catalog checks and show explicit ASCII Hindi failure status with a saved Use English action.

## Unreleased - Optional retainerless timer (I495)

- Add an account-level timer on Main, disabled by default with a configurable 30-minute interval. It uses automatic admission and normal task eligibility for the logged-in, registered character, considering ordered tasks in both phases without changing the Settings editor's selected account.
- Start a fresh interval on enable, login, reload or interval changes, and measure subsequent intervals from timer-owned run completion. Blocked expiry retains one pending opportunity. FULL STOP disables the saved timer; existing manual actions and AutoRetainer phases are retained.
- Allow AutoRetainer to be absent. Installed busy, unreadable or externally suppressed AutoRetainer blocks admission; timer-owned runs reuse the existing suppression lease and conditional release. Character-session changes cancel owned work through the existing settling path.

## Unreleased - Stylist completion status (I473)

- Report Stylist becoming idle as finished with an unverified equipment result, rather than claiming success. Retain immediate idle completion, the 45-second busy timeout, polling errors, character/job/gearset guards, existing handoff safety and the rule against duplicate native equipment work after an accepted Stylist request.
- Translate the new completion status through all fifteen existing catalogs. Focused equipment tests pass 18/18; the unchanged VMX launcher passes Debug/x64 with zero errors and the existing PInvoke.User32 dependency warning.

## Unreleased - Button sizing (I491)

- Use font-aware Toolbar sizing for ordinary buttons and reduce Main and default FULL STOP action heights to full text/icon content. Preserve fonts, existing native ID selection, actions, requested widths and small/dense controls.
- Current Debug/x64 compilation passes. Final actual-product native checks pass 4482 assertions across 32 focused scenes and 80 pointer activations, with integer exit 0 in all 2 routes. Coverage uses English/Hindi captions, original exercised font roles, both densities, 100/150 percent scale and enlarged text; game/GPU acceptance remains separate.

## Unreleased - CJK atlas construction

- Request a 4096 x 4096 managed atlas and merge one bundled Noto CJK face per font role for the selected language, including Simplified and Traditional Chinese aliases. Preserve existing font sizes, glyph ranges, Windows and symbol fonts, and font lifecycle.

## Unreleased - Native titlebar shortcuts

- Add Settings, the global Enabled toggle, Run All, Cancel and FULL STOP to Main's native titlebar while retaining every body control. Recheck the existing engine/DAD handoff admission for Run All and the active run for Cancel; retain global-disable cleanup and the manual Run All policy. Reserve native icon space in the version title without changing the window identity, motion, opacity or saved geometry. Local verification and game acceptance remain separate.

## Unreleased - Jumbo Cactpot planter route

- Route both initial Jumbo approaches through the two supplied clearing points in order. Retries retain their unfinished leg; broker/cashier handoffs remain on the NPC side. Preserve final stop, range and target-settle checks and all purchase/payout evidence.
- Suppress deliberate recovery jumps only for Jumbo navigation, retaining stall reissues and other callers' existing behavior. Add Broker and Cashier route-test buttons at the bottom of Main's advanced test controls; they reuse production travel/settlement and stop in range without interacting or recording scheduled completion. Live clearance acceptance remains user-controlled.

## Unreleased - GitHub Actions dependency alignment

- Pin the existing AethertekUI Actions checkout to published revision `6c193cf06ac67f954c549cafc2033ac0efdd630a`, which includes the Hindi text host and renderer. This fixes missing-text-API compilation after a consumer is published before its library; local workflow validation and hosted build results are separate.

## Unreleased - Hindi text and editor shaping

- Add the complete 1,601-entry Hindi catalog after the fourteen existing language choices. Shape authored Devanagari through the consumer-owned AethertekUI text host, including font-status paths, retained controls, search editors, tabs and appearance captions. Preserve native control identities, editing values, font roles, service messages and automation behavior. Keep game-rendered DTR text in English for Hindi because it cannot use the ImGui text renderer. Debug x64 builds with zero errors and the existing PInvoke.User32 dependency warning; the focused native probe passes 8,347 assertions against identical product/checker core bytes, covering catalogs, original glyph-role sizes, controls, editors, tabs, scope restoration and raw collection/Verminion details. Game, GPU and IME acceptance remains separate.

## Unreleased - Window appearance and transparency

- Add the Window appearance settings section with retained colour, compact and language controls, independent main-window visibility preferences, and a main transparency switch. Save opacity/fade preferences through the existing configuration: 100% normal, automatic 50% after ten unfocused seconds by default; clamp opacity to 10 to 100% and delay to nonnegative values. Apply opacity once after native End and motion restoration for each window tree, including chrome, owned content and images. Build/configuration checks and game acceptance remain separate.


## 2026-10-06 - Continued Glimmerscale verification

- Crystal Perch marker43 verifies held-bait preparation, arrival/facing and two normal casts, then the game rejects gathering for insufficient inventory space. Keep it Untested. Marker44's isolated Debug cleanup-only reload is native-verified: existing Full Stop settles, no new collection attempt starts, rod is down and original bait 29717 is restored. Exact original AutoHook state and unchanged AR plans pass. Include native bait in the existing Debug Stop snapshot; pause the goal as requested, with coverage 7 Tested / 341 Untested. Collection's general full-inventory handling remains unfinished. No inventory sale/discard or new machinery is introduced.
- Glimmerscale is now Tested: marker42 lands the target at 05:54:25 EDT on cast 3, measuring 13.5 ilms. Native caught=7 and automatic Stop settles at 05:54:28; original AutoHook presets, selected preset, flags and cast settings restore exactly, and protected AR plans are unchanged. The preset-container ID already changed with the fresh client session before marker42; it matches that session's pre-copy state. Coverage is 7 Tested / 341 Untested.
- Remove the one-time interrupted-preset Debug cleanup after its native verification. Prepare marker43 for Crystal Perch (7682), held Butterworm and the equipped level-71 Fisher, using normal casting and opportunity scheduling. Pause the agent goal after this next test settles, as requested; preserve versions 1.0.0.1 / 0.9.7.0 and public IPC.
- Match the existing window-opacity cache key to Dalamud WindowSystem.Windows IWindow elements, resolving the two compilation errors encountered while building the fishing DLL. Preserve the existing cache behavior.
- Reject a territory change while collection waits for its window or fishes, using the existing attempt cleanup and scheduling. Marker41's terminated session moved from the fishing territory into an inn while still in AwaitWindow; the cause of termination remains unknown.
- Prepare marker42's one-time isolated client7 Debug startup cleanup for the exact saved preset/selection left by that terminated marker41 process. Validate both recorded objects, then use AutoHook's native Select, RemovePreset and Save after existing full cleanup. Preserve unrelated presets and flags; remove this temporary Debug action after verification. No saved recovery data, new IPC or retry machinery is added.
- The freshly restarted marker41 session makes eight native Glimmerscale attempts before the 05:30 EDT opportunity end, cleans up/returns and automatically selects another opportunity for the same held-Butterworm target. No target landing is verified; coverage remains 6 Tested / 342 Untested. Preserve source versions 1.0.0.1 / 0.9.7.0.

## Unreleased - Main presentation

- Show detailed task status and WIP badges in Main, group automatic task rows under Task, State & dependencies and Actions, and arrange the narrow header and actions in two-field/three-field rows. Add the search magnifier and accent outline while retaining existing automation, manual table widths and native control identities. At minimum width, wrap passive headings and move complete task captions below their switch/favorite controls when needed; keep a readable status column beside WIP, or move the badge beneath it. The unchanged launcher passes with the inherited NU1601 warning and zero errors. Fresh minimum-width English Main passes 9,552 native checks across twenty scenes, both densities and scales 1/1.5; heading/body columns align exactly, original identities and configuration remain, and paused progress plus six allowances are readable through native scrolling. Numeric summary localization now uses six source-owned progress/preparation templates in fourteen 1,593-key catalogs, preserving provider detail and raw values. The pre-appearance compiled run passes 225,045 checks including 770 focused progress assertions; English Main passes 6,503 checks, and minimum-width English/Vietnamese Main passes 9,599/10,147 checks. Remaining reference checks and managed-host/game acceptance remain open.

## Unreleased - UI readiness translations

- Correct Japanese Ready and Korean Ready now to report readiness status instead of compatibility or an instruction. Keep runtime status values, native controls and automation unchanged. The unchanged launcher build passes, and its delivered assembly passes 221,822 catalog/helper checks across all fourteen exact 1,587-key catalogs, including the concurrent fishing additions. Managed-host and game acceptance remain separate.

## 2026-10-05 - AutoRetainer fish protection and verified coverage

- Hold the sourced collection facing through the existing positioning-readiness wait using the native rotation helper, and require the observed angle to match before accepting CanFish. Marker40 reaches horizontal arrival but its one-shot rotation drifts from -1.1934 to -0.4566; native Cast status 1128 prevents casting and exact cleanup/return pass. Marker41 keeps the same point, Glimmerscale, held Butterworm, half-second refresh and two-second readiness deadline, without adding an angle sweep, retries or settings. Marker41 verifies the sourced angle and native CanFish at 20:31:12 EDT and enters the normal waiting phase; target catch remains pending.
- Measure collection ground arrival with separate two-yalm horizontal and vertical limits, then retain native navigation settlement, sourced facing and CanFish verification. Marker39 stops 1.942 yalms away horizontally but 1.917 yalms below the sourced point; the combined three-dimensional radius prevents arrival and the attempt times out without casting. Exact AutoHook restoration and configured return pass. Marker40 retains Glimmerscale, held Butterworm, ordinary scheduling and unchanged versions/public IPC; native fishable arrival remains to be verified.
- Accept collection arrival within two yalms of its sourced casting point, then stop navigation, apply the sourced facing and require native CanFish before casting. Marker38 reaches the Nophica's Wells bank but stalls 1.986 yalms from the exact source; the old 0.75-yalm gate prevents arrival despite completing the route. Cleanup/return settle without a cast. Marker39 retains native casting/readiness gates, the same Glimmerscale target and held Butterworm, without adding retry machinery.
- Include actual position, sourced destination, distance, mounting and ownership in collection's existing casting-position navigation timeout. Marker37 prepares Glimmerscale with held Butterworm and reaches Western Thanalan; its 12-waypoint path completes immediately, while arrival remains unverified. Marker38 keeps the same target and scheduling for diagnosis without adding recovery/retry machinery.
- Carp Diem is now Tested: marker36 reaches Old Gridania and lands the target at 19:41:34 EDT, measuring 14.5 ilms, on native cast 13. The last cast completes after the weather window ends; target-caught Stop settles rod, original bait, lifecycle, navigation and travel at 19:41:38. Fresh native caught=6, exact AutoHook restoration and unchanged protected AR plans pass. Coverage is 6 Tested / 342 Untested. Continue with Glimmerscale (7714), held Butterworm and current gear through ordinary weather windows; marker37 preserves versions and public IPC.
- Resolve fishing spots in a separate city territory through an unlocked native aethernet destination in that territory. Lifestream owns the primary-crystal and shard sequence; collection still requires target-territory arrival before positioning and retains Stop ownership. Avoid unused shard-position lookups. Marker35 reached New Gridania instead of Old Gridania for Carp Diem and timed out without a cast; exact AutoHook restoration and unchanged protected AR plans pass. Marker36 resumes the same held-Crow-Fly target with unchanged versions and public IPC.
- Dawn Maiden is now Tested: marker34 starts casting at 19:14:37 EDT and lands the target at 19:18:24, measuring 43.6 ilms, on cast 9. Native target credit requests Stop; rod, original bait, lifecycle, navigation and travel settle at 19:18:28. Native caught=5, exact AutoHook restoration and unchanged protected AR plans pass. Coverage is 5 Tested / 343 Untested. Continue with Carp Diem (7701), held reusable Crow Fly and current gear through ordinary windows; marker35 preserves versions and public IPC.
- Validate AutoHook's actual Cast availability, including its cached status, cooldown and block-casting state, before collection's single `/ahstart` request. Enable once for framework refresh, wait while its cache catches up, and report native Cast/CanFish, mounting, bait and position through existing startup/failure diagnostics. Reject a pre-existing block before supplies/travel and retain user state. Marker32's Judgeray command was processed but rejected by AutoHook; native casts remained zero and exact cleanup/return passed. Marker33 keeps the same target and existing scheduling without adding retries, a logger or saved settings.
- Judgeray is now Tested: marker33 starts native casting at 18:39:37 EDT and lands the target at 18:44:15, measuring 38.8 ilms, on cast 11. Its single start uses AutoHook's actual available state, zero cached/native Cast statuses, no block and native CanFish. Target-caught Stop settles rod and owned work at 18:44:19; native caught=4 and exact AutoHook restoration pass, with protected AR plans unchanged. Coverage is 4 Tested / 344 Untested. Continue with Dawn Maiden (7944), the same held Wildfowl Fly and current gear; marker34 retains ordinary future-window scheduling and unchanged versions/public IPC.
- Dark Knight is now Tested: marker31 lands the target at 17:09:34 EDT, measuring 40.7 ilms, on native cast 14 after waiting for its weather window. Target-caught Stop settles rod, collection, lifecycle, navigation and travel at 17:09:38. Fresh native observation reports caught=3; exact AutoHook restoration and unchanged protected AR plans pass. Coverage is 3 Tested / 345 Untested. Continue with Judgeray (7695), held reusable Wildfowl Fly (2623) and current gear through its ordinary time windows; marker32 preserves versions and public IPC.
- Marker30 reaches Dream Goby's casting position and makes 19 native casts; Crayfish Ball then exhausts, triggering normal rod cleanup, exact AutoHook restoration and configured return. Dream Goby remains Untested. Select Dark Knight (7689) using held reusable Crow Fly (2614), current Fisher gear and normal weather-window scheduling. Marker31 retains native stock/action checks and target-caught Stop without purchasing replacements or changing versions/public IPC.
- Bloody Brewer is now Tested: marker28 lands the target at 15:58:26 EDT, measuring 15.3 ilms, on native cast 50. Native target credit triggers Caught Stop; collection, lifecycle, navigation and travel settle at 15:58:30, and fresh observation reports caught=2. Exact comparison restores all five original AutoHook preset IDs, both selections, six flags and original cast settings; AR cleanup plans remain unchanged with zero catalog-target overlaps. Coverage is now 2 Tested / 346 Untested. Continue the active held-bait goal with one compatible target at a time.
- Select Dream Goby (7692) for the next isolated held-Crayfish-Ball run. Marker29 reaches Central Thanalan through Black Brush Station but cannot cast at the sourced position and facing. Marker30 retains the verified primary-position travel fix, removes the unused city-shard branch and includes actual position, distance, rotation, mounting and native Cast status in the existing failure message. Preserve one owned travel request, native arrival verification, normal window scheduling and target-caught Stop, source versions and public IPC. Dream Goby remains Untested pending catch and exact cleanup.
- Resolve collection travel from the territory's distinct primary teleport destinations before comparing native positions. City shards that are never sent to Lifestream no longer cause an unrelated missing-position lookup to fail preparation. Marker27 selected Bloody Brewer with held bait and restored AutoHook after the pre-cast travel failure; marker28 resumes the same target through the normal reload action. Native catch acceptance remains pending.
- Stop isolated single-target supply preparation with a named exhausted-bait reason when no held strategy bait remains, keeping the selected held-bait run from purchasing replacements. Normal collection restocking remains available.
- Marker28 live route verification: client7 loads the exact rebuilt marker, dispatches Bloody Brewer once, reaches New Gridania through Lifestream, verifies the sourced casting position/facing and begins native casting at 15:42:30 EDT. Sustained casting and target catch acceptance remain pending in the selected TODO; no one-cast Stop is armed.
- Continue the isolated client7 Lazyparasite fishing run with Bloody Brewer as the sole target and native priority pin. Use held Crayfish Ball and current Fisher gear, retain the native target-caught Stop and normal continuous casting/window scheduling, and proceed to another held-bait target after verified catch and restoration. Marker27 changes the executable reload selection without changing release versions or public IPC; live catch acceptance remains pending in the existing TODO.
- Add a saved opt-in collection checkbox to remove every catalog big/fabled fish from AutoRetainer discard, Unconditional Sell and Quick Venture Sell lists in all cleanup plans, including matching supplementary stack flags. Preserve unrelated entries, validate every plan before mutation and persist through AutoRetainer's native save path. Apply on enable, registered login/reload and collection start; show the result and a manual reapply action. An enabled protection failure prevents collection start.
- Show curated Tested/Untested counts, a filter, a list column and selected-fish status. Great Gudgeon is Tested from the verified catch and completed cleanup; the other 347 targets remain Untested. Keep verification separate from per-character Caught progress and reuse the existing catalog and TODO.
- Bloody Brewer is the next single-target recommendation using held Crayfish Ball and the current level-71 Fisher gear. This change starts no new catch goal. Preserve VERMAXION 1.0.0.1, ADS 0.9.7.0 and public IPC.
- Verification: all 241 focused collection, fishing-policy, AutoHook and AR checks pass; fourteen language catalogs validate the new strings. Final Debug x64 build passes with zero errors and the existing NU1601 warning. Client7 loads marker26 through the R: DLL overwrite and retains the enabled checkbox. The preceding cleanup removes and saves 347 sale entries; all target list/flag overlaps remain zero, unrelated plan data and AutoHook state match exactly, and native coverage reports 1 Tested/347 Untested. Existing target credit stops the reload before purchases, travel or casting; cleanup settles. All 24 deployed files match the complete payload by direct byte comparison. Visual layout acceptance is not claimed.

## 2026-10-04

- Live client7 catch: marker23 continuously cast through two normal forecast windows and landed Great Gudgeon at 21:09:46 EDT, measuring 14.3 ilms, on its fiftieth cast. Native target credit triggered Caught Stop; the rod stowed and collection, lifecycle, navigation and travel settled at 21:09:50. Exact comparison restores all five original AutoHook preset IDs, both selected GUIDs and saved enabled/autostart/ocean/collectable/DTR flags. No other collection target or new bait was selected. Marker24's bait-receipt correction builds successfully as Debug x64 with zero errors and the existing NU1601 warning; 229 collection/fishing-policy/AutoHook checks pass. The settled R: overwrite reloads marker24 at 21:12:12; its one dispatch reads the existing target credit and stops before supplies, travel or casting, with cleanup settled at 21:12:16 and a fresh caught=1 observation. Exact restoration passes again, all 24 deployed files match the payload, and the selected TODO is complete. The delayed-bait receipt branch was not separately needed in the catch run. Versions remain 1.0.0.1 / 0.9.7.0; source is unstaged and unrelated changes are preserved.

- Verify original bait restoration on a later collection update after one native ChangeBait request. Retain normal cleanup ownership until receipt is observed; unload still restores the exact owned presets and saved flags while reporting any unverified native bait receipt. Marker23's fresh reload dispatch and eight continuous casts through 20:54 confirm the casting-startup fix, with Great Gudgeon still pending. Prepare marker24-bait-receipt in the existing unwatched output without interrupting that active run; versions and public IPC remain unchanged.

- Keep the collection's 30-second casting-startup guard armed only until a native cast is observed. Normal pauses after reeling in no longer fail an already casting attempt; reset the observation only on a new fishing start or meal restart. After an in-flight cast settles, permit rod stow when native Quit is usable and the fishing condition is clear, even when the rod state has not returned to PoleReady. Marker22 loaded and dispatched once with held Crayfish Ball, made two casts and caught Princess Trout plus Chub before exposing the guard bug. Prepare marker23-casting-startup-guard for recovery through the authorized client7 reload; Great Gudgeon catch and cleanup remain pending.

- Correct the isolated client7 verification outcome to an actual Great Gudgeon catch. Restrict this reload's ordinary collection run to item 7688, use its held Crayfish Ball stock before restocking, and skip optional cordial purchases. Keep normal window and casting behavior; replace the one-cast and timed test Stop with native target-caught credit followed by existing Full Stop/cleanup. Preserve ordinary unscoped collection and versions 1.0.0.1 / 0.9.7.0. Maintain the active run and pending catch in the existing todo.md; the previous Princess Trout cast does not satisfy this goal. Marker22-great-gudgeon-catch is the next authorized build/reload intent; native catch remains pending.

- Correct the isolated client7 automatic Stop guard to its observed native `A:\ff14\xivlauncher7\FishCollectionClient7Verification\VERMAXION\VERMAXION.dll` path; use `R:` only for the authorized artifact overwrite. Prepare marker19-native-path at version 1.0.0.1 with the Return milestone and 15-minute run limit. Debug x64 builds successfully with the existing NU1601 warning; the complete 24-file payload retains ADS marker14 at 0.9.7.0.
- The manual client reset restores the existing Dalamud log. Fresh native records load VMX marker18 and ADS marker14, confirm level-71 action filtering and mandatory Identical Cast rejection before travel, and show cleanup plus selection of another opportunity after supply and travel failures. The game rejects the inspected teleport attempts for insufficient gil; actual casting and Stop during active return remain unverified. Reconcile completed Lifestream work before deploying marker19; add no independent logger or watcher.
- Deploy marker19 through the existing R: overwrite path after the inspected native travel rejection and completed Lifestream tasks. All 24 deployed files match the prepared payload by direct byte comparison; versions remain 1.0.0.1 / 0.9.7.0. Native startup at 18:26:47 confirms marker19 and the A: path; one collection dispatch at 18:26:51 explicitly arms automatic Stop at Return with a 15-minute bound and retains Great Gudgeon as the priority pin.
- Marker19 verifies automatic Stop during configured return at 18:30:04: Lifestream abort is requested, collection retains the YesAlready lease and AutoRetainer suppression through cleanup, and Idle plus explicit external-work settlement follows at 18:30:05. No collection target or return retry follows Stop in the inspected window. A separate scheduled stables visit settles at 18:30:29. Prepare marker20-fish-stop for the next ordinary collection run, using the existing native-fishing milestone and 15-minute bound; actual casting remains pending because the inspected travel requests lack gil.
- Marker20 loads and arms its Fish Stop milestone at 18:35:14. Great Gudgeon travel succeeds, but arrival at 18:36:23 immediately rejects the cached native CanFish state in the same update that applies sourced facing; cleanup, configured return and automatic selection continue. Let sourced facing settle for at least 500 ms and allow native casting readiness up to two seconds to refresh before rejecting the same position. Apply facing once, reset this readiness interval if the character leaves the position, and preserve normal failure handling without cast retries or alternative positions. Prepare marker21-facing-settle at unchanged version 1.0.0.1; live acceptance remains pending.
- Marker21 builds successfully as Debug x64 with the existing NU1601 warning; all 223 focused collection/fishing-policy checks pass. The existing complete 24-file payload contains marker21 and is verified against its build inputs; deployed marker20 remains unchanged until its active attempt settles.
- Marker20's 15-minute limit independently verifies automatic Stop during owned positioning navigation at 18:50:14. Full Stop retains ownership through rod/external-state cleanup, then reports Idle and explicit settlement at 18:50:16. The subsequent scheduled stables visit completes and releases ownership at 18:50:44; capture the existing AutoHook configuration before deploying marker21 for its restoration comparison.
- Marker21 is deployed through the existing R: overwrite path with all 24 files matching the prepared payload. Native startup and one collection dispatch at 18:51:52 arm the Fish milestone. Great Gudgeon's sourced facing is applied at 18:52:59; native casting readiness passes on the later update at 18:53:00, AutoHook starts with Crayfish Ball, and the native fishing milestone fires at 18:53:10 with Fishing=True and rod=Hooking. Full Stop preserves the cast in flight; AutoHook is disabled only after the rod settles at 18:53:20. Collection reaches Idle and explicit external-work settlement at 18:53:22, with no subsequent collection target or return in the inspected window.
- The post-Stop AutoHook snapshot restores the exact pre-run preset ID set, selected preset and saved enabled/autostart/ocean/collectable flags. Preserve the pre-existing collection-looking preset instead of deleting by name. The separate scheduled stables visit finishes and releases its ownership at 18:53:48. Native casting, automatic Stop during return and positioning, the run limit, in-flight cast settlement and exact preset/configuration restoration are now verified on client7; this does not claim the rare target was caught. Source versions remain VERMAXION 1.0.0.1 and ADS 0.9.7.0, with public IPC and user-managed gearset confirmation unchanged.

- Append Vietnamese, Brazilian Portuguese, Indonesian, Polish and Turkish after the original nine UI languages; retain saved locale codes and settings. All fourteen catalogs include the authored collection inspection, supply, readiness and cleanup messages. Hindi remains unavailable pending correct Devanagari shaping.
- Translate collection status compositions at their display boundary, including the uncommitted-character panel, native intuition/spectral state, cleanup and configured-return outcomes, and nested authored supply failures. Keep raw fish/item names, provider detail, padded values, LF/CRLF exception text, command tokens and runtime logs intact. Prefer specific complete status templates before multiline fallback. Automation, native IDs, plugin and configuration versions are unchanged.
- Preserve saved postprocess task order during the host's Newtonsoft reload by replacing that seeded list instead of appending to it. Verify both custom order and missing-property defaults through the existing UI/configuration tests and Dalamud's pure serialization helpers. The dashboard translates collection detail and blockers only while drawing; scheduling classification and runtime status values stay unchanged.
- Keep dashboard account aliases and current-character names on one line and preserve their exact text; localize only the empty/default labels. These read-only identity cells no longer route saved names through status translation.

## 2026-10-03 - Collection travel and native action readiness

- Return only after an attempt actually moves the character. Preparation failures without movement clean up and continue normal opportunity selection; keep the configured priority pin.
- Full Stop prevents collection targets and return retries, requests cancellation of owned navigation where supported, and retains external-state ownership until work settles, including Ocean voyage cleanup.
- Build AutoHook solver profiles from the equipped Fisher's native action unlocks. Omit unavailable optional Mooch II and Makeshift Bait improvements, use unlocked Patience, and reject incompatible strategies with named mandatory requirements before supplies or travel.
- Enable AutoHook one collection update before issuing its single start command, allowing its cached native action availability to refresh after preparation and meal cleanup. Keep normal failure handling instead of adding cast retries.
- Bound the isolated client7 Debug reload attempt with a source-selected travel, return or native-fishing Stop milestone and a run limit. Invoke existing Full Stop once, retain collection ownership during settlement, and log when the existing lifecycle and external navigation have released for the next DLL overwrite; add no saved setting or watcher.
- Preserve VERMAXION 1.0.0.1, public IPC, user-managed gearset confirmation, and the existing bounded-log verification workflow.
- Verification: 273 initial collection/fishing/AutoHook checks and 199 ADS purchase/catalog checks pass; both Debug x64 builds succeed. All 229 focused collection/fishing-policy/AutoHook checks pass again after the marker15 rebuild. Marker15 selects Stop during return with a 15-minute run limit, builds as Debug x64 with no errors and the existing NU1601 warning, and replaces the configured DLL at unchanged version 1.0.0.1. The existing complete 24-file payload includes this build and ADS marker14 at 0.9.7.0. Refresh the compiled UI dependencies before the plugin DLLs; direct byte comparisons verify all 24 payload files match the configured staging folders.
- Native markers07/08 confirm level71 unlock filtering, named mandatory Identical Cast rejection without travel or return, cleanup/return after movement, and continued opportunity selection. Marker07 confirms guarded Crayfish Ball and Honey Worm purchases. Marker08's Full Stop at 19:43:58 retained ownership through verified cleanup and Idle at 19:44:00, with no new target or return. Its resumed run reached The Gobfather's verified casting position and dispatched at the 20:20 weather window, but AutoHook rejected the start before its enabled state update; the 30-second unobserved-cast guard cleaned up and returned normally. Successful native casting and Stop during active return remain pending.

- Native marker13 loaded at 23:02:44, selected the Great Gudgeon priority pin, and reported level 71, Gathering 942, Perception 768, maximum GP 665 and gearset 1. Automatic Stop fired during owned travel at 23:03:00; Lifestream abort succeeded, cleanup retained the YesAlready lease and AutoRetainer suppression, and collection reached Idle with explicit external-work settlement at 23:03:02. Later navigation belonged to a separate scheduled stables run, which also completed and released ownership at 23:03:30. No collection target or configured collection return followed Stop in the inspected window.
- Marker15 is confirmed in the copied DLL, including a completed in-place overwrite. Client7 has automatic reloading enabled, but the bounded post-overwrite log window through 23:18 contains no marker15 startup or matching reload event. The previously loaded marker13 collection run remains settled; return and casting results are not inferred from a build or stale load.

- Resume with a fresh compiled marker16-return-stop change, retaining the return milestone and 15-minute bound. The Debug x64 build succeeds with the existing NU1601 warning, preserves version 1.0.0.1, and is confirmed to differ from marker15 before overwriting the configured DLL at 23:30:36. Refresh the native LastWrite timestamp after the copy and verify the complete 24-file payload against staging. The bounded post-copy log through 23:31:53 contains no marker16 native record or reload event. Direct byte comparison also confirms that the mapped DLL and the workspace UNC DLL are the same content; native return and casting verification remain pending.

- Migrate the complete client7 development payload to R:\xivlauncher7\FishCollectionClient7Verification, using VERMAXION marker17-r-return-stop and ADS marker14. Scope the compiled automatic Stop guard to the new R: DLL location, retain the return milestone and 15-minute run limit, and preserve versions 1.0.0.1 / 0.9.7.0. Build Debug x64 with no errors and the existing NU1601 warning; verify all 24 copied files and package contents by direct byte comparison.
- Replace only the two development-location paths and their matching settings keys in client7's existing Dalamud configuration. Preserve working plugin identities, enabled/automatic reload flags, profile membership and all unrelated configuration. Native adoption of the R: paths and the subsequent reload remain unverified.

- Verify the new R: overwrite path with a second fresh executable marker18-r-return-stop build. Build Debug x64 successfully at unchanged version 1.0.0.1, overwrite the existing R: DLL at 23:49:50 after checking for intervening collection activity, and refresh its native LastWrite timestamp. Verify the updated package against all 24 R: payload files and confirm both saved development entries still have automatic reload enabled. The bounded native log window through 23:51:41 contains no marker18 load or development-plugin reload after the R: overwrite. Native path adoption remains pending; the running instance must apply the new development locations before its file watcher can observe the R: DLL.

## 2026-10-03 - Readable controls and current-character visibility

- Keep action and profile labels on one line, measure their translated widths, move exhausted rows before sizing fields, and retain usable editor widths. Character rows scroll horizontally when needed and distinguish the runtime current character from the settings selection.
- Restore the current assembly version in the main title bar while preserving its native window identity. Return Watch Ocean Fishing windows to the main controls through its existing configuration/save behavior. Settings continues to expose all four supported fishing repair modes and the repair threshold.
- Resolve the existing library artifact copy from TargetDir so custom build output paths remain valid with or without a trailing separator.

## 2026-10-03 - Fish collection reload action

- Expose Fish collection as an independent manual dashboard and `/vmx debug` action. Share its native-data, selected-character and ownership readiness checks with Start collection; retain normal opportunity scheduling and cleanup. The existing Fishing action continues to run Ocean Fishing.
- Refresh the isolated client 7 fishing build marker and expected plugin path for bounded live verification.
- Report Fisher observation, exact owned strategy identifiers and selection/inspection outcomes at their existing lifecycle boundaries. Update the fishing UI lock regression check for the current localized radio-button wrapper.
- Keep task descriptor construction free of UI-frame localization. Client 7 exposed a reload failure before dispatch when the Custom Deliveries and Chocobo Stables descriptors accessed the drawing context; translate their status text only during rendering.
- Resolve AutoHook configuration members from the most-derived declaring type so typed preset properties that hide base properties do not cause ambiguous reflection matches.
- Wait within the existing reload cleanup deadline for collection's engine and AutoRetainer ownership checks; a world-ready frame alone does not establish that the previous return has settled.
- Scope ADS vendor discovery to the selected supply's exact item ID, avoiding a synchronous resolution of unrelated catalog items during preparation.
- Explain collection reload registration waits through changed native readiness and dialog states in the existing debug status; retain registration before inspection, dispatch and purchases.

## 2026-10-03 - Complete UI resource coverage

- Complete identical nine-language resource key coverage, retaining existing localized-only labels. Preserve empty, raw and indexed service-message arguments during UI localization without changing runtime messages or automation.

## 2026-10-03 - Character settings selection

- Give account defaults and saved characters a dedicated, scrollable Settings sidebar. Keep task categories in a separate settings picker above the editor; narrow windows retain an explicitly labeled character picker.
- Selecting a profile updates its editor and saves through the selected account, without redirecting the runtime account or character. Preserve search, sort, enabled-setting filters, reset/delete menus and default synchronization.
- Gate Verminion planning, Custom Deliveries live progress and Chocobo Stables live controls on both account and character identity when editing saved profiles.

## 2026-10-03 - Managed UI symbol coverage

- Merge the locally installed Segoe UI Symbol face into each managed UI font role. The DTR display-mode tooltip uses U+26AB (black circle), which Segoe UI regular/semibold/bold and Dalamud's Noto CJK faces do not contain. Keep explicit font readiness and missing-glyph checks; Windows font files remain outside plugin artifacts.
- Use the verified Noto TTC face mapping (Japanese 0, Korean 1, Simplified Chinese 2), with the selected locale first. Include English fallback text in the required glyph inventory and identify the font role in missing-glyph diagnostics.
- Adopt the approved main header, status cells, task groups and compact presentation, with shared relative themes and appearance selectors. Preserve saved task widths, native helper IDs and manual utilities. Reuse `CompactUi`; add only `UiLanguage` and `UiAccentRgb` preferences.
- Separate Settings' editing account from the active automation account, including character sorting, default application and scoped saves. Repair lossy Unicode writes and complete the authored window, tooltip, Settings and displayed-status translation inventory in nine embedded resources. Preserve raw names and command tokens while formatting typed UI numbers and dates with the selected culture. Game font, interaction and visual acceptance remain pending.


## 2026-10-02 - Build and release repair

- Pin GitHub builds to SDK 10.0.201 and pass the downloaded Dalamud library path. Restore and build plugin projects with matching configuration, platform and runtime; stop on restore failure.
- Keep build tokens read-only and release writes in a separate job. Use packaged manifest versions for untagged releases.
- Local launchers build the plugin directly in the pinned environment and return its exit status.

## Unreleased - full UI redesign (operator visual acceptance pending)

- Adopt shared rounded window chrome and native minimize animation in all six windows and font status, retaining IDs, constraints, saved expanded geometry and existing hooks. Native and game verification remain pending.
- Fix panel outlines that cut through task tables at wider window sizes by using the full table bounds. Move Krangle Names beside Enabled in the dashboard header, above task scrolling; retain saving and name-cache clearing.
- Match the supplied references with shared slate surfaces, cyan selection and progress, near-white labels and headings, muted metadata, limited mint Ready and amber blockers across all six windows. Use plugin-owned built-in bold Axis headings at 28 logical pixels for Dashboard/Settings and 20 for sections; preserve the default body font. Apply scaled one-pixel borders, four-pixel control rounding, six-pixel panel rounding, 36-pixel controls, 44-pixel red FULL STOP and disabled alpha 0.95. Compact UI changes padding and gaps only.
- Keep Favorite / Task / Actions at every width, with separate collapsible Due now, Blocked, Scheduled later, Complete and Manual utilities panels; Favorites stays flat. Show readable cadence, ownership and readiness under each task, preserving full tooltips while removing generic repeated status and ENG/SCH codes. Measure Favorite, reserve 180 scaled pixels for Actions and stretch Task. Use V3 table IDs per view/group for native manual resizing and persistence. Measure visible button labels only; keep Run/Resume and Settings together and extra actions, including CPU campaign, on full-width lines beneath.
- Add the large dashboard heading and explicit Current scope. Put status and controls to the right at content widths of 760 logical pixels or more and beneath scope otherwise. Keep navigation above search and both above task scrolling; short status uses its natural height and lengthy diagnostics scroll within three lines. Allow 520-pixel widths; 620-pixel minimum heights in Dashboard, Settings and Verminion leave room for their fixed headers and scrolling bodies.
- Group the Settings sidebar by every task category and use a task picker above a full-width editor below 760 logical content pixels. Move character search, sorting, filtering and context actions into the character scope picker. Preserve account rename, default inheritance, synchronization, confirmations and exact task-settings navigation.
- Add Fish collection's viewing-character selector, inspection-based Readiness column and selected-fish panel. Show permanent Verminion cleared progress as a cyan bar and separate campaign from mission/weekly panels; keep Resume, red FULL STOP and guarded purchase/prize warnings above scrolling. Use Item / ID / Action ordering and an internally scrolling registrable list with a separate Bulk actions panel, retaining scope checks, import previews and cancellation. Keep Debug's saved selection, natural-height status and red FULL STOP visible above its scrolling task list.
- Verification: 168 existing focused checks and all 939 tests pass with PlatformTarget=x64; the isolated Debug x64 build succeeds with the existing PInvoke.User32 version warning. Modeled enabled/disabled text contrast is at least 4.79:1 on the specified surfaces. Headless native ImGui checks exercise the shared widgets in 108 representative surfaces and 18 manual-resizing cases across default/compact widths 520, 700 and 1100 at 100%, 150% and 200% scale, using 17/20/28-pixel reference fonts. These checks do not render the production windows or establish visual acceptance: operator screenshots still need comparison with the supplied PNGs. This UI pass leaves version files unchanged and preserves public APIs, configuration schema, automation behavior, prerequisites, saved progress and manual utility identities. The separate concurrent version bump to 0.8.0.2 is retained. No client launch, reload or deployment.

## Unreleased - narrow automation fixes

- Keep Ocean Fishing paused while the boat waits for players to load, without exhausting the 90-second route-transition timeout. Pause the three-minute duty-entry timer during the client's own loading screen. Preserve placement, casting and recovery once loading ends for both Ocean Fishing providers.
- Correct the shared daily-reset clock to 15:00 UTC so Mini Cactpot ticket clearing and its next-run timestamp follow the game's reset. Preserve the weekly reset at 09:00 UTC.
- Start enabled, due Mini Cactpot and stable feeding automatically for the logged-in character when automation is idle. Retain normal scheduling checks, task ordering, AutoRetainer suppression and cleanup; suppress immediate repeat attempts after failures or untrainable stable visits.
- Add per-character Marketboard controls for an opt-in, current-world purchase of one Thavnairian Onion through Emptor API 5, with positive unit-price and tax-inclusive spending limits. Buy only for the capped personal rank 10-19 stabled chocobo when onion stock is zero; keep onion use manual and retain the free-quest path when buying is disabled.

## Unreleased - Big and fabled fish collection (live acceptance pending)

- Add an opt-in collection window for 335 big fish and 13 Ocean fabled fish, with per-character native log progress, saved Fisher observations, pinning, readiness explanations, recommendation overrides, supplies, price limits and optional native audio alerts.
- Bundle attributed numeric conditions, bait and predator chains, folklore, successful casting records for all 301 overworld locations, and 55 Ocean strategies. Correct Ealad Skaan's fractional midnight window, Namitaro's predator weather distinction, Akupara's sunset condition and Ocean time mappings. Forecast the native 144-row route cycle with its observed 88-slot phase, including newer Ruby routes.
- Commit one selected character to each opportunity; inspect unavailable observations before target selection or buying, coalesce equipped-item changes, normalize exact NQ/HQ food effects and verify effective readiness before casting. Prepare at minus 60 minutes with a minus 45-minute positioning goal. Use AutoHook's solver and exact temporary preset identities, owned ADS currency requests and current-world Emptor orders with tax-inclusive budgets. Preserve casts in flight and retain ownership through purchase, navigation, rod and preset cleanup.
- Verification: the latest focused runs pass 398 VERMAXION fishing/collection/ownership checks and 191 ADS purchase/catalog/compatibility checks. Debug x64 builds and the complete 24-file payload preserve the current source versions, VERMAXION 1.0.0.1 and ADS 0.9.7.0. Both embedded collection resources and all 301 big-fish casting locations are verified.
- Scoped client 7 evidence confirms native Fisher level 71, Gathering 942, Perception 768 and maximum GP 665 with a certain gear baseline, character commitment to Great Gudgeon and exact VMX-owned AutoHook preset selection. No meal is required for this target. Acquisition correctly rejects existing vendor/selection UI and restores AutoHook. Arrival, an attempted catch, food-dependent native behavior, Ocean strategies and final live cleanup acceptance remain pending.

## Unreleased - G9 offspring production (live acceptance pending)

- Wire the ability printer and separate colour seeker to dedicated Choke-abo V3 workflow operations. Save independent requested quantities, show verified matching progress, and retain resume/stop behavior and spending limits. Require the new endpoints before starting production; older Choke-abo builds cannot silently treat it as pedigree progression.
- Pause when the requested matching quantity completes and provide an explicit Start new batch action. Resume preserves counts across reloads. G9 production, quantity accounting and final visual acceptance still require live verification.

## Unreleased - chocobo stables (XIVLauncher7 own-chocobo feeding verified)

- When the personal rank 10-19 chocobo is capped and inventory has no Thavnairian Onion, close and settle the stable UI, then use Wiggly Quest's existing single-quest route for an unfinished free-onion reward or its sidequest prerequisites. The current Quest sheet has two rewards, one onion each: Landing a Stable Job and A Hunter's True Nature. Skip completed rewards, respect current job/level, MSQ gates and route availability, and stop after an onion is in inventory. Verify native quest completion and the reward stock; onion use remains manual. Retain the selected quest with a temporary Wiggly priority when priority persistence is disabled, wait for an accepted quest to be selected, and remove only the inserted entry after completion, Stop or reload. Preserve existing priorities, stop conditions and saved quest settings. Marker 29 verified Landing a Stable Job complete on XIVLauncher7 at 21:47:22 local: onion stock increased from zero to one, the temporary priority was released, four roots remained, and the engine returned to Idle at 21:47:24. The other reward chain and interruption cases remain unverified live.
- Accept estate teleport arrival in the matching world, outdoor client territory and ward, then approach the stable and require the exact selected plot before interacting. This handles landings outside the yard without selecting another estate's stable. Verify Shared Estate 1 return, stable approach and personal-bird revalidation during the marker 29 onion visit.
- Verify the final marker 30 payload loaded on XIVLauncher7 at 21:51:33 local, returned to Shared Estate 1, retained one onion and four roots, dispatched no further onion quest, closed its menus and returned to Idle at 21:52:00. Debug x64 build and 65 focused checks passed; release version remains 0.7.0.0.
- Add a disabled-by-default Chocobo Stables task, per-character estate and own/scanned-other chocobo selection, task ordering, Run/Scan actions and Lazyparasite selection through `/vmx debug`. Distinguish loaded local FC membership from unavailable data; resolve Shared Estates 1–3, personal estate, apartment and FC estate from native teleport entries.
- Recognize native HousingEventObject stables as well as EventObj when approaching the selected estate. Account for housing-object hitboxes when checking interaction range, matching the stables reference's four-yalm surface distance. Log one bounded lookup summary per visit with candidate kind, distance and targetability, so a rejected nearby stable is diagnosable.
- Keep stable UI ownership after closing the roster, dismiss a returning parent menu through its native cancel callback, and settle before releasing the task. Read populated roster identities through the addon's manually managed renderer nodes instead of its empty generic list count, and select the revalidated row using the native list-event contract.
- Preserve ordinary world-ready character registration before native stables access or reload cleanup. Guard inventory, teleport, housing and menu reads while character data or the area is loading, require loaded housing territory pointers, and dispatch menu cleanup only from framework updates. Wait for cleanup settlement before another visit. Crash recovery remains unverified.
- Identify the isolated XIVLauncher7 verification payload with startup marker `stables-client7-20260930-30` and its separate `StablesClient7Verification` DLL path; retain release version 0.7.0.0.
- Read the owner's separate Personal Chocobo renderer, include it once in the scan, and select its revalidated identity through its registered native button event. The other-bird list can be empty while the owner's chocobo remains present and trainable.
- Recognize an empty roster page only from the visible native empty-state message and hidden bird list, so an empty page can settle without accepting unreadable rows. Include remaining feed and broom stock in the completed-visit record.
- Refresh the first roster page through the native page-list event when reopening the stable window, so a retained selected-page index cannot leave the bird list unpopulated. Match the upstream event target and selected-index handling.
- Refresh the native teleport list after world-ready registration before resolving the selected stable estate, matching Dalamud's aetheryte-list service.
- Skip optional cleaning when no Magicked Stable Broom is in inventory and continue to roster/training checks while retaining the saved cleaning preference. Do not attempt supply purchases, including for characters without FC access or on a free trial.
- Verify feeding the personal rank-10 capped chocobo at Shared Estate 1 on XIVLauncher7 through a temporary, authorized test allowance. Marker 23 loaded at 20:57:51 local, accepted the exact no-EXP cap warning and dispatched one Reward. Krakka Root stock changed from five to four, the same bird showed native cooldown `In 59m`, cleanup settled and the engine returned to Idle at 20:58:12. Restore normal cap guards in marker 24: loaded at 21:01:45, skipped the capped bird without another Reward, retained four roots and returned to Idle at 21:01:59. Debug x64 build and 64 focused checks passed. Cleaning with a stocked broom and other-bird selection remain unverified.
- Scan the selected stable's roster and revalidate the selected bird before training. Recheck feed availability after selection and unchanged stock before Reward; stop and close an unexpected training confirmation. Clean Fair/Poor stables with an inventory Magicked Stable Broom (8168), then train once using Krakka Root (8165). Report stock, cleanliness, cooldown and companion rank/experience caps; supply purchasing, colour feeding and onion consumption remain manual. Verify training with one feed consumed and native cooldown, and cleaning through broom consumption plus Good cleanliness. Stop through existing task ownership and FULL STOP cleanup.

## Unreleased - custom deliveries and narrow fixes (runtime verification pending)

- Learn from and improve on the general idea of VSatisfy's custom-delivery feature from awgil/ffxiv_satisfy revision 1ab3f9f with the required compatible support source under DeliverySupport. Add a disabled-by-default weekly character task, task ordering, overview, manual action and `/vmx debug` selection. Retain Artisan crafting and purchases, Questionable gathering and the original feature settings.
- Allow multiple delivery types and jobs. Select the closest verified NPC progress below 150, capped at that goal, or accept only bonus routes. Respect native character/NPC allowances, rank eligibility and craft/mining/botany/fishing preferences. Correct NPC indexing and achievement sampling; unknown progress stays visible and data refreshes with windows closed.
- Add AutoHook preset/bait fishing for custom deliveries, checking rod and casting prerequisites, counting qualifying collectibles and stopping before turn-in. Restore task-owned AutoHook state and expose prerequisite or cleanup failures.
- Default custom-delivery fishing bait to Versatile Lure (29717) and normalize saved or entered 0 to 29717. Preserve other bait selections and surface the exact missing bait.
- Resolve custom-delivery NPC/vendor destinations with vnavmesh's native NearestPoint query, allowing Tamamizu's below-sea-level mesh without the global reachability filter. Check arrival before projection and retain the two-unit height search and distance validation, avoiding an Idyllshire floor projection about 13 units below Adkiragh. Preserve reachable-point queries for other consumers, including stables. Reuse the existing 12-second ground-navigation recovery tracker, measuring horizontal progress so jumps cannot hide a stall. Stop the old route before requesting a fresh native path, following the FrenRider/ADS/LootGoblin pattern. Own the cancellation-capable vnavmesh query so a cancelled task cannot later start movement. Log requested/resolved destinations, distance, path completion, recovery and arrival. Account 3's 2026-10-01 native run reached the Tamamizu ingredient vendor, purchased materials, crafted the selected six items and reached Kurenai; allowance changes verified all six turn-ins at 16:45:40-16:45:51 local. Account 4's earlier run used the old installed DLL and rejected the vendor projection after loading; acceptance with the repaired build remains pending.
- Recognize Artisan's queued and active work through IsBusy, reject another request or an active stop request, and accept automatic crafting-stance exit after the owned batch. Close an open stance only when needed and require the planned qualifying inventory before turn-ins. Cancellation during queued preparation can still leave a later Artisan start queued.
- Feed qualifying inventory and native allowance changes into delivery watchdog progress. While the owned fishing handler runs, retain its existing ten-minute deadline without qualifying fish; other delivery stages keep the normal watchdog. Native crafting, gathering and fishing acceptance remains pending.
- Confirm custom-delivery overflow warnings containing `Unable to receive the following items:` during owned turn-ins, allowing delivery credit when scrip storage is full without depending on the item list or final question. Verify each turn-in through the native allowance change.
- Reuse the Cactpot approach/interaction flow for delivery vendors and turn-in NPCs: navigate to the known position before requiring visibility, resolve the live NPC by base/instance ID, wait for spawning, close to its valid interaction range and retry until the owned UI actually opens. Handle a vendor selector that appears after the interaction frame and progress NPC dialogue. Add interaction diagnostics; the Firmament vendor stall awaits live retesting.
- Keep production within planned turn-ins: verified progress 147/150 permits three items, further limited by character/NPC/rank allowances and eligible inventory. Correct Wiggly gathering's total-at-target-quality request when existing lower-quality collectibles already qualify, and log planned and missing quantities plus the Artisan request.
- Stop custom-delivery production at the next satisfaction-rank boundary. Read required rank quests from the game's NPC data, run a pending gate through Wiggly Questionable's single-quest API, verify native completion and resume delivery selection with refreshed requests and allowances. Complete a gate reached by the last batch even if weekly allowances are exhausted; FULL STOP cancels only the owned quest. Show pending quest and satisfaction progress in the overview. Native quest/cancellation verification remains pending.
- Use Wiggly Questionable (`WigglyQuest`) for custom-delivery gathering and dependency status. Its current build has no VSatisfy gathering/stop IPC, so use its native gathering registry/controller with request ownership checks and cancellation; VERMAXION retains delivery selection and turn-ins. Native gathering verification remains pending.
- I443: read AutoHook's current `AutoHook.Presets.Config.Configuration.C` while preserving the existing AutoOceanFish accessor and save behavior. I452's related report remains pending current-version runtime verification.
- I435: cancel interrupted VERMAXION-owned AutoRetainer postprocessing on disconnect and release its ownership through existing cleanup. Preserve the existing Ocean Fishing relog path.

## Unreleased - chocobo goals and progression UI (runtime acceptance pending)

- Add separately saved pedigree-9 offspring goals: a desired inherited ability with quantity, and a colour seeker accepting multiple colours with a total quantity. Use Lumina names, ability icons and named colour swatches; preserve these settings in character copies.
- Add searchable ability choices and readable summaries for both quantities, plus selected colour names and a clear-selection action. Copy the full goal settings without copying racing allowance consumption.
- Add a permit objective for explicitly producing a missing current-pedigree counterpart. Pause when changing this objective and use dedicated Choke-abo V3 operations so an older executor cannot silently advance the pedigree instead. The final progression target stays unchanged.
- Keep production start unavailable until native offspring ability and colour inspection is verified. The request path rejects production goals instead of silently treating them as ordinary pedigree progression. Production matching, quantity accounting and breeding execution remain unfinished.
- Show registered pedigree and racing rank separately, native inherited/learned abilities and colour, covering readiness and the next action. Keep Pause/Resume/Stop accessible, and show daily race-count settings only in daily racing mode.
- Open the daily settings directly with `/vmx chocobo settings`. Progression Resume rejects daily-racing mode and unavailable production goals before clearing the saved pause; choosing a batch goal cannot silently start ordinary racing.

## Unreleased - Jumbo Cactpot purchase fixes

- Route overdue ticket purchases to the broker when no payouts remain, including during the payout window, so partial purchases can resume instead of being marked not due.
- Recognize purchase receipts at any MGP price, preserving four-digit numbers and requiring system-message metadata. Advance only after a matching receipt and handle the native next-ticket prompt.
- Read current-drawing numbers from the ready purchase input and buy only missing tickets. Random mode excludes existing and newly purchased numbers, keeping each choice stable until its receipt; Fixed mode still permits repeated numbers.
- Leave unreadable ownership and reward-list-only results incomplete with a clear reason. Existing payout counts and closed confirmation windows cannot establish current-cycle completion. Live verification remains pending.

## Unreleased - Verminion CPU bot (in progress)

- Replace the weekly victory target with a selected CPU mission (1-24, default 2, recommended for farming) and a separate successful-clear count. Expose these controls beside Run in `/vmx v` and in settings; keep permanent campaign completion separate. New manual runs count fresh matching victories, while Resume/reload retain their progress across weekly resets. Existing weekly wins, permanent clears, unrelated missions, unknown results and abandoned admissions cannot satisfy a replay request. Keep saved mode numbers, participation defaults, purchase limits and battle tactics unchanged. Focused lifecycle coverage passes; the new UI and mission replay still need native verification.
- Separate the permanent campaign action from weekly goals with a Complete or continue 24 CPU challenges button and an explanation that cleared stages persist across weekly resets. Keep the campaign button visible in dashboard Favorites and on its own line. Rename Win X to Stage 2 win farming and CPU rewards to Tournament checks / prizes, and show the selected weekly behavior above its Run button, including intentional losses. Explain that win farming is optional for the weekly participation reward. Battle strategies, saved mode values and goal accounting are unchanged.
- Refresh the Stage 15 and 24 previews with the verified local campaign replay, including Stage 24's third-attempt victory and its preceding uncredited input timeout and defeat. Keep the repeated-win limitation explicit; no battle behavior changes.
- Observe Stage 24 ground-warning creation and removal commands independently of rendered VFX lifetime. Keep validated warning geometry through empty visual snapshots, discard it on native removal or replacement, and hold commands while a new warning is unreadable. Dispose the scoped observer on cleanup. Preserve existing roster, battle decisions and attempt limits. Added one focused lifecycle regression; native circles retained for about seven seconds, towers for twenty seconds, tower arrivals and cleanup verified. The local Stage 24 replay cleared on attempt three in 8:10, credited its victory once, confirmed all 24 clears and stopped automatically. The first attempt's existing input-settlement timeout remains unresolved and uncredited; the second was a verified defeat.
- Recover a reserved minion purchase on an explicit native Run/Resume when ADS has reset to an empty idle state and minion ownership, inventory and balances prove unchanged. Retain the exact quote and reservation, recheck caps and the gil reserve, and permit one guarded ADS request. Changed or unknown evidence still stops; recovered completed purchases continue to registration without adding a second receipt. Add one focused regression. Native recovery verified one 2,400-gil hatchling purchase, registration and continuation to Stage 20.
- Refresh the existing debug reload marker for native continuation of the saved campaign and purchase reconciliation. Battle strategies and attempt limits are unchanged.
- Add a Check planned minions button to /vmx v. It reads the current character's ownership for every minion in the 24-stage plan, shows the registered total, and gives each missing minion's short manual acquisition source. Checking starts no purchases or quests and adds no saved setting.
- Keep pursuing Odin until the main army reaches melee range. A nearby selected attacker or attackers within five metres could previously suppress movement while most of the army remained behind the boss. Read actual army arrival, react to smaller boss moves and avoid an extra selection at the final-phase transition. Keep the guide-directed special and existing three-attempt stop. Added one focused regression; the current character's Stage 15 replay remains pending after its limit stop.
- Return separated Stage 15 attackers individually after the main party reaches its healing gate. The local attempt left seven fully healed Gentlemen at the gate and one injured unit near Odin, then correctly timed out without result credit. Keep the existing recovery and campaign attempt limits. Added one focused regression test; native verification is pending.
- Keep a selected minion or group through camera framing by using camera keys for its pending order. After two defeats with the prior code, the local Stage 12 run cleared on its first attempt with this fix while the game was out of focus, then advanced automatically to Stage 13. Result exit now allows 60 seconds for the return transition and checks an observed return before applying its timeout; the prior exit took about 45 seconds. The new run's exit succeeded in six seconds; a fresh exit longer than 30 seconds remains unverified.
- Inspect and register inventory minions when Run or Resume begins with Verminion's setup or challenge menu already open. Close the owned Return/Cancel menus first, then use the ordinary inventory and roster checks before selecting the next stage. This lets a newly acquired quest reward satisfy the roster without a separate manual registration step. Queue and battle reconciliation keep their existing paths; native replay remains pending.
- Reject Questionable minion acquisition when an unfinished route quest is blacklisted. After reserving priorities and the reward stop, wait for the provider to select the requested quest before starting it; an unrelated selection releases the reservation without starting quest work. Reloaded preparations require a new manual handoff. Native verification confirmed blacklist rejection, the correct accepted-quest start, reload observation without duplicate submission, and cleanup after the provider stopped an incomplete trial.
- Check DAD's local duty ownership directly before Questionable minion acquisition. Its network coordinator readiness does not describe the local duty bridge; keep an absent or busy bridge blocked without requiring a network coordinator for single-character questing.
- Verify stages 2–11 on another local character, all on their first fresh attempts. Its stages 1–2 were already unlocked; Stage 1 replay remains pending. The Stage 2 weekly run reused nine existing wins, credited one victory and stopped at exactly 10/10. Stage 12 correctly blocked before admission for the missing Wind-up Gentleman.
- Show the missing DAD requirement beside Questionable minion acquisition and disable that action until its existing IPC reports ready. Recheck readiness when invoked, so an absent provider produces a clear prerequisite message before any quest handoff instead of a raw IPC error. The disabled action and prerequisite text are verified on a client without DAD.
- Finish leaving Verminion's challenge and parent menus before handing a missing minion to ADS. A local campaign run exposed a gap where ADS started navigation before the parent menu appeared, then correctly rejected the unexpected UI without spending. Native replay verified both menus closing before ADS dispatch, one Zu Hatchling purchase for 10,000 MGP, its exact receipt and registration. Foreign interactions remain blocked and every vendor action stays in ADS.
- Keep Verminion status, Run, Resume and FULL STOP above a separate scrolling area for settings and guides. Group weekly settings and purchase limits under an expandable heading, and keep the stage-preview controls usable at narrower widths. Reduce the new window's initial height for smaller displays. Native layout and purchase-limit editing are verified on the newly selected local test client.
- Bind Recordkeeper registration to the observed tournament title. A changed period returns to the Recordkeeper for its own entry and reward check; old registration cannot authorize the new allowance or mark it exhausted. Reject a registration response naming a different tournament. Period-transition behavior has regression coverage and awaits live verification.
- Handle the Recordkeeper's known prize dialogue and owned rankings window, keeping the rewarded tournament separate from the current tournament notice. Save claim intent before accepting the exact prize prompt; require a saved acknowledgement and exact MGP increase before recording the receipt. Interrupted claims are never resubmitted, block competing purchases/matches, and survive FULL STOP, reload and weekly reset. Show pending and verified claims in Verminion/settings. Prize handling has regression coverage; live reward verification remains pending.
- Preserve the native CPU duty ID through queue ownership, reload, cancellation and result observation, including Master Tournament. Reject mixed queues and unrelated ready pops, and require a successful admission save before Commence. A tournament result cannot mark a campaign stage clear. New tournament entry and battle controls remain disabled pending verification.
- Continue remaining weekly participation after the Recordkeeper explicitly closes entries or fresh registered-tournament counters show all 15 matches used. Keep unknown allowance and prerequisite rejections blocked; later runs still inspect tournament and reward opportunities. These additional branches have regression coverage and await native verification.
- Keep the last readable tournament notice and visible counters per character across reloads, with its observation time shown in Verminion and settings. Saved observations never authorize entry or credit results; each CPU rewards run reads the game again. Correct the mode description to explain entry preparation and closed-period participation, while tournament battles and reward claims remain under development.
- After the Recordkeeper positively reports a closed tournament, finish only the remaining weekly participation through the existing ordinary CPU loss routine. Wait for the owned menu to close first; future runs still inspect tournament and reward availability independently of weekly completion. Native verification completed an already-met weekly goal without admitting another match; partial-week accounting has regression coverage.
- Apply the existing battle-roster requirement before pre-travel purchases, avoiding a needless Mammet request for an unlocked participation or CPU-information run. Entry minion requirements and purchase limits remain enforced by their existing paths.
- Handle the Recordkeeper's known registration menus and exact confirmation, require a positive registered/already-registered response, then refresh visible tournament allowance before preparing the CPU-only Master Tournament entry. Reject unrelated prompts and mixed duty selections. Entry preparation stops before Join; open-period registration still needs live verification.
- Verify Home World return, the native Master Tournament screen and list selection without queueing a match. The ordinary closed-period flow recognizes the upcoming tournament, selects Nothing and reports its next start time. Checked entry and open-period registration remain unverified.
- Read the Gold Saucer Verminion tournament notice before checking registration eligibility in CPU rewards mode. Display only visible valid counters; hidden values remain unknown and never credit matches, victories or rewards. A visitor replay read the current notice and stopped at the Home World gate without an admission or credit. Registration, NPC battles and rewards remain under development.
- Wait for visible "Receiving data" notices in the parent or Verminion panel to disappear before accepting tournament text, even if old text and counters remain populated.
- Verify Stage 24 with Wind-up Gentlemen and all 24 campaign clears on the current test character. The game reported Victory and the full completion mask after the final stage; repeated-win reliability is not established.
- Enable Stage 24 in ordinary campaign runs with the existing roster and three-attempt limit. Correct the earlier inferred six-minute limit: the verified victory's native match length was 7:51. Retain the bounded control window and positive-result requirement.
- Reassign a Stage 24 tower after an interrupted movement order leaves its candidate wounded outside the tower. Keep a living occupant already inside or still travelling on its verified order. Native evidence showed the old candidate blocking healthy replacements; replay remains pending.
- Exclude every observed circle when choosing a Stage 24 dodge destination, and reassess a saved destination if another warning covers it. Preserve a pending escape through unrelated warning changes while that destination remains safe. Native evidence exposed one destination inside a second circle and repeated command interruptions. Missing safe endpoints stop without credit; native replay remains pending.
- Finish a pending Stage 24 tower order when a new remote circle leaves its entire route safe. Repeated circle changes had cancelled the same order before movement, leaving the tower unoccupied. Safe pending-order preservation has native evidence; expired towers and unsafe routes still interrupt the order.
- Keep Stage 24's tower occupant assigned while sending other attackers back to combat individually after circles clear. A defeat after six minutes exposed lost attack time from holding the whole army through every tower. Individual attack orders and protected tower arrivals have native evidence.
- Verify ADS certificate purchases end to end: Wind-up Odin and Wind-up Cursor, two certificates each, one receipt per item, registration and standalone completion pause. The four-certificate cap was fully accounted for; battle use remains pending.
- Reuse the bounded selection candidates for Stage 24 tower orders when an overlapping weak minion receives the click. Only move a verified healthy individual; exhausted candidates preserve the battle and reassess at the existing strategy cadence. Alternate selection followed by tower movement has native evidence.
- Add a separate per-character Achievement Certificate cap and exact purchase accounting. The Verminion window can request Wind-up Odin or Wind-up Cursor through ADS, prefer owned inventory items, register the result and stop before further battles. Saved requests and receipts prevent duplicate purchases across reloads. Native acquisitions are verified; optional support compositions remain pending.
- Verify ADS travel to Jonathas and claiming available Achievement Certificates. Show the verified acquisitions and still-pending battle compositions in the Verminion window.

- Accept a different healthy Gentleman when the native tower click selects its overlapping model. Verify that it is one living friendly minion and track that actual unit for movement and arrival; exact identity is still required for other individual-unit mechanics.
- Update Stage 24's admission message and preview to distinguish implemented responses from the still-unverified full clear, and show the current development time limit. Correct Stage 20's preview to include its observed fresh mixed-roster clear.
- Keep the circle escape point near the current attack target to reduce travel after the warning clears. Tower movement now has another observed arrival without repeated selection. Allow nine minutes of bounded Stage 24 development control within the existing ten-minute result timeout; the six-minute probe ended before the add phase could finish. Final clear remains pending.
- Preserve an existing Verminion result screen during its selected debug-reload cleanup so the service can read the outcome before closing it. Explicit FULL STOP retains its normal cleanup. Native replay of this reload boundary remains pending.
- Verify one Stage 24 tower resolution: the assigned Gentleman took the 358 HP hit while the other seven avoided that damage. A later individual-selection failure left its match uncredited; passive reload recovery preserves that distinction. Full-stage completion remains open.
- Keep a stable Stage 24 escape point for each circle and prioritize the exposed selection anchor. Live movement showed that repeatedly choosing the nearest side for different stragglers could reverse the party through the warning. After a verified tower movement command, let the individual finish travelling instead of repeatedly selecting it. One tower arrival is observed; these corrections still need replay.
- Add development Stage 24 responses to the visually identified ground warnings: move exposed groups clear of red circles, send one healthy Gentleman into a tower and verify its arrival. Hold normal movement through active warnings while allowing bounded replacement summons. Interrupt stale orders on warning transitions and remove diagnostic image delays. Live damage avoidance, tower resolution and the final clear remain unverified.
- Verify native Stage 24 ground-omen path, position and lifetime readback. Preserve its paired diagnostic image from unrelated selection-retry captures so the effect can be identified visually before changing battle behavior.
- Observe the director's ground-effect slots through the native ownership and transform layout established by the code inspection. Bound changed-state samples and image requests, validate native class identities, and retain no effect pointers. Effect identities and coordinates still need runtime verification before driving movement.
- Follow the captured director's effect-creation and transform calls with bounded code reads tied to the observed executable layout. Keep this diagnostic-only; no unknown native method is called and no warning behavior is assumed.
- Extend the one-time native director code inspection to its nearby update/effect routines after the initial window exposed a separate 30-slot VfxData collection. No warning semantics or gameplay rule is inferred from that collection.
- Identify the native Verminion director by its content type and inspect one bounded executable-code window through its verified vtable in the existing diagnostic log. Its event entry ID changes between battles. This research locates battlefield state without adding a signature, tool or runtime memory dump. Also clear observation state if probe initialization fails.
- Give Stage 24 regrouping its own battle timer so frequent replacement waves cannot postpone it indefinitely. Rejoin separated attackers beyond six yalms while preserving an army still travelling together; Stage 12 keeps its existing distances and timing. Native effectiveness remains under test.
- Include bounded Bahamut animation-state changes and native director identity in Stage 24 diagnostics. The director-update hook initialized but exposed no updates during the first attack cycle; warning detection is still unverified.
- Observe at most 64 native director updates during the existing Stage 24 development window through ECommons' existing hook. Release it with the other owned battle diagnostics. Complete scene coverage still showed only permanent arena models and effects; no director category is yet treated as a mechanic.
- Reuse the tested pursuit regrouping policy for isolated Stage 24 attackers. Include object-table draw roots and scene model paths in the existing bounded image diagnostics: effect callbacks alone have not identified tower or circle warnings. Native verification remains pending.
- Remove the experimental Stage 24 effect-based retreat: native HP readback shows damage already occurred when its supposed warning arrived, and the inferred end event could leave attackers held at a gate. Preserve bounded event timing/HP and individual selection-effect observations to resolve the mechanics; ordinary admission remains blocked.
- Test a Stage 24 gate retreat during the native effect interval that was paired with a visible red ground warning and party damage. Reuse phase interruption, healing-gate movement and pending-result preservation; hold new attack waves until the ending effect is observed. This development tactic and tower handling remain unverified, and ordinary admission stays blocked.
- Hide visible Verminion battle panels by their actual loaded addon names during the diagnostic image, preserving results and confirmations. Move the single effect image later in the observed lead-up to party damage while ordinary battle controls continue until the short capture preparation.
- Request one diagnostic image after the first observed boss-attached effect that preceded party losses. Match the image with a native snapshot and temporarily hide the battle status panel; restore it through existing cleanup. This identifies the effect visually and does not treat its filename as a movement trigger.
- Reuse Stage 12's faster pursuit and verified group selection for Stage 24. Native snapshots showed the moving add outrunning repeated five-second ground orders while the army trailed behind. Preserve a party already in melee; native validation remains pending.
- Align Stage 23's prerequisite text with its observed clear. Change the existing static-effect probe from updates to creation after repeated zero-callback observations; capture path/source only, since constructor transforms do not prove final placement.
- Verify background window capture renders the game without taking focus. Reuse the existing boss camera zoom for Stage 24 and let hidden panels render before its single add-phase image; the first image was obscured by the small window's UI. Tower and circle detection remain unverified.
- Include declared scene decals and their texture paths in the existing bounded Stage 24 diagnostic, since ground markings need not be VFX objects. No warning identity is inferred from a texture filename.
- Request the existing diagnostic image from the client's window surface when it is in the background, and capture Stage 24's two-add phase once. Window-surface rendering remains unverified; a saved image alone is not proof that it contains the battlefield.
- Verify actor-effect callbacks arrive on the game thread in Stage 24. Report only positions resolved from the object table: the actor-effect return value did not expose the static-effect transform layout in the native probe. Attack and tower identities remain under investigation.
- Allow up to six minutes of Stage 24 development control within the existing ten-minute result timeout: the two-minute probes ended above half boss health, leaving later phases unobserved. Bound static and actor-effect diagnostics to that window and 64 distinct paths through ECommons' existing native events. Report callback delivery/thread and release subscriptions on stop, result, timeout and unload. Ground-warning identities remain unverified; no movement is inferred from effect names.
- Include AreaObject entries, native object state and scene-effect paths/positions in the existing bounded Stage 24 snapshots. The first probe exposed neither cast IDs nor distinct tower objects, so mechanics remain unidentified rather than inferred from names. Scene reads use the existing ClientStructs declarations and do not modify effects.
- Resume an already abandoned battle only for passive result observation and cleanup. Do not issue battlefield commands, replace its admission or credit its eventual result. FULL STOP still prevents reload dispatch.
- Verify fresh first-attempt clears of Stages 21–23 on the current test character, including the published Gentleman strategy for Twintania. Record Stage 20's fresh mixed opening, defender summons and special. Fresh campaign evidence now covers 1–23; Stage 24 mechanics and repeatability remain unverified.
- Preserve Stage 24's admitted match for passive result observation and cleanup after its bounded development control ends. Stop after a confirmed defeat for mechanics review instead of automatically repeating the observation. Unknown results and the existing battle timeout remain unsuccessful.
- Verify Stage 16 on the first mixed-roster attempt after three Zu-only defeats: use the guide's Mammet stone attackers and reserve four Zu Hatchlings for defense through the existing mixed-roster control. Nasty Peck and automatic Stage 17 admission were observed. Repeated-win reliability remains unverified; Odin support remains a guide option.
- Review Jonathas's certificate minions and show relevant guide alternatives in stage previews: Odin support for 16/19/22, Cursor's DEF debuff for 23, and White Mage Minion of Light healing for 24. Show Odin/Cursor ownership without changing the required roster or buying anything. Certificate claims and purchasing remain an ADS acquisition gap.
- Verify a fresh Stage 15 clear with Wind-up Gentleman on the second attempt, followed by Stage 16 admission. The later prompt-replacement change still needs runtime validation.
- Send lone Stage 15 replacements promptly instead of waiting for four units or 60 seconds; retain the opening assembly and final-phase movement guards. Reuse the existing bounded post-special readback for Odin and Twintania. Runtime validation remains pending.
- Include native hitbox radius and facing in the existing bounded battle snapshots to diagnose pursuit distance without inferring melee range from model size.
- Verify one Stage 12 clear on the final strategy's third attempt after two defeats, followed by automatic Stage 13 admission. Require Wind-up Gentleman, keep startup targeting on Demon Brick, widen the native camera, pursue from behind and rejoin separated attackers. Preserve the army by disabling its withdrawing special. Repeated-win reliability remains unverified.
- Keep Stage 12's rear destination stable across decisions and cover both approach sides and four boss orientations in a focused regression. Shorter pursuit checks still require native press/release completion and verified selection; the contact diagnostic runs once even when an unfocused screenshot is unavailable.
- Verify Stage 7 with the Zu roster on its third attempt after two defeats. Keep the losses separate from victories and describe the limited reliability in stage guidance.
- Verify Stage 6 with Wind-up Airship attackers and Zu Hatchling defenders, including Imp phase handling and automatic transition to Stage 7. Verify return travel from the completed vendor purchase through Lifestream's active-aetheryte readiness signal.
- Approach a loaded Gold Saucer aetheryte before requesting Minion Square through Lifestream; its local aethernet API requires shard range.
- Verify ADS's capped purchase of one Zu Hatchling for exactly 10,000 MGP, once-only receipt accounting and inventory registration after reload. No duplicate purchase or FATE was performed.
- Remove Baby Bat from every campaign requirement. Use permanent Gold Saucer stock Zu Hatchling for Stage 6 defense and Stages 7/16; use the published Wind-up Gentleman strategy for Odin, saving its withdrawing special for the final 25% with eight attackers. Update ownership checks, cost accounting tests and stage guidance. These roster changes still need live clears; no FATE execution is added.
- Require ADS for FC Buff Refill and Fishing. Show it unconditionally in task dependencies, block FC scheduling/manual starts and fishing startup before work begins, and recheck Fishing after relog. Vendor Stock also lists ADS as its purchase provider.
- Verify ten consecutive Stage 2 victories with the Mammet roster on the current test character, stopping exactly at the configured weekly victory target while preserving the existing four wins.
- Show the planned farming stage during initial preparation instead of a previously selected campaign stage.
- Delegate fishing food and repair vendor travel, plus NPC selling, to ADS. Preserve fishing's stock goals and AutoRetainer sell settings. Generic cleanup defers to ADS-owned vendor UI instead of closing its shops or confirmations. Native fishing validation remains pending.
- Move FC buff purchases to ADS's correlated company-action endpoint. Retain stock goals, inventory reconciliation and buff activation in Vermaxion; remove its vendor travel, quartermaster interaction, purchase confirmations and shop cleanup. Native validation remains pending.
- Explain ADS stock routing and Baby Bat's FATE-dependent vendor in settings. Distinguish earlier minion purchases from the new ADS handoff's pending live verification.
- Delegate Gysahl Greens, Dark Matter and Versatile Lure stocking to ADS's existing purchase runner. Vermaxion only requests missing quantities, observes the matching result and cancels its owned request; remove its vendor navigation, NPC interaction, shop callbacks and UI cleanup.
- Delegate minion vendor acquisition exclusively to ADS. Remove direct vendor travel, targeting, shop callbacks and confirmations from Verminion; retain its character budget, receipt accounting and inventory registration. The correlated guarded handoff is under validation.
- Request required vendor minions through ADS after inventory registration, before unnecessary return travel to the Saucer. Add Baby Bat to capped acquisition; ADS discovers and visits Junkmonger Nonoroon in Upper La Noscea, where nearby FATEs can temporarily remove him. Travel and purchase remain pending live verification.
- Verify fresh uninterrupted clears of challenges 1-5 on the current test character and remove the temporary first-three replay path. Challenge 6 correctly stops before admission when Baby Bat is missing.
- Select a registered minion from an occupied palette slot for tutorial briefing summons. Empty slots and stale entries for unowned minions cannot progress the tutorial. Reloading an active tutorial reads its current instruction instead of waiting for a new one before acting. Runtime revalidation is in progress.
- Skip dead or obscured hatchlings when selecting an individual tutorial unit, so a candidate hidden by the top UI does not prevent selecting a visible one for its special action.
- Reuse the existing clear-then-select battle control for the tutorial special and bring an isolated hatchling back to its action party before checking Execute Action. Verify the clicked friendly unit and let movement settle before trying the special. Live testing confirmed regrouping enabled the special and advanced the tutorial to healing.
- Accept the tutorial's explicit Victory result only against its matching saved admission, recording its permanent clear separately from weekly wins. Refresh participation from the native Challenge Log. Abandoned, unknown and duplicate tutorial results cannot advance the campaign. A fresh uninterrupted tutorial replay and automatic Stage 2 transition are now verified.

- Read native constant strings in the existing bounded addon diagnostics, so tournament information text is captured rather than reported as a non-numeric value.

- Include the observed duty, result and saved counters in the existing paused reload diagnostic without starting a run or recording a result. Live FULL STOP is verified at the owned queue and after battlefield selection/movement: queue withdrawal, cleared admission, paused reload without restarting, and no credit for the cancelled battle's later defeat. Weekly counts and campaign progress stay unchanged. Remove all temporary lifecycle test hooks; retain permanent required-minion acquisition through Questionable.

- Explain the Hildibrand handoff's existing duty-provider setup in the acquisition panel: solo unsynced trial settings, FrenRider's eight-player ADS handoff, and ADS maturity eligibility. Keep these settings under the providers' control and distinguish route setup from a verified trial clear.
- Release the unstarted Before-AR login gate as soon as registration identifies this character's saved minion acquisition, before reload actions and ownership readback. Preserve truthful ownership instead of hiding an active hold from DAD.
- Explain the actual minion-acquisition admission blocker, including existing Vermaxion work, DAD ownership, AutoRetainer state, registration or a pending reload action.
- Keep FULL STOP's message explicit while Questionable acquisition cancellation or cleanup is pending, and report a failed cancellation save instead of implying reload persistence was verified.
- Make the acquisition guard safe during plugin construction; Before-AR startup runs before VerminionService exists and rechecks the saved handoff after character registration.
- Make required-minion acquisition a permanent action in the standalone Verminion window. The Wind-up Gentleman route delegates unfinished Hildibrand quests to WigglyQuest's native priority list and reward-quest stop. Questionable owns quest steps and the configured DAD/FrenRider/ADS duty execution; Verminion remains paused and blocks its own new work without blocking DAD. Preserve handoff ownership across reload, never replay an uncertain dispatch, cancel owned acquisition through FULL STOP, and release only inserted priorities and the reward stop. Resume registers the reward through ordinary setup. Live start, active reload without replay, FULL STOP, owned priority/stop cleanup and cancelled reload are verified. Reward completion and registration remain pending. Remove the temporary character-specific launcher, debug-only quest-by-quest acquisition and lifecycle test hooks.
- Add Stage 24 targeting for Bahamut and one Clockwork Twintania: keep the chosen add while it lives, return to the boss after its observed death, and retain the choice across temporary missing-object snapshots. A fresh battle observer seeing one remaining add stays on Bahamut. This guide-based behavior still needs live verification; tower and circle handling remain unavailable.
- Align Stage 24's required roster with the published Gentleman-only guide, use its 30-point summon cost and prompt reinforcement orders, and preserve tower units by disabling its party-withdrawing special. Show the missing minion and guide in the Verminion window. Ordinary admission remains blocked until tower, circle and add handling is implemented and verified; this change has no live battle evidence yet.
- Verify the selected client's DAD bridge accepts WigglyQuest's checked Meta settings and queues the exact checked regular duty. Battle on the Big Bridge has an observed unsynced clear through DAD, FrenRider and ADS; the remaining acquisition trials are unverified. Remove temporary reload/readback/start actions after the proof.
- Include ADS, DAD and FrenRider in the existing acquisition-provider diagnostic so the selected duty stack is visible during setup.
- Cover a pending match crossing weekly reset and reload: refreshed participation is not counted twice, stale/unknown/duplicate results add no victories, and cancellation preserves permanent clears, spending and campaign attempt limits.
- Verify FULL STOP during the owned Hildibrand setup handoff and refusal to restart after reload; remove the temporary one-shot stop test after observation. Quest progress and campaign attempt limits remain intact.
- Add a bounded Debug setup snapshot of ARR Hildibrand quest progress and available duty providers for the authorized test-character acquisition of Wind-up Gentleman. Quest and trial execution remain separate from this readback.
- Use the current job's unsynced level for Verminion quest prerequisites, so a temporary FATE level sync does not incorrectly block a previously eligible character after reload.
- Check Home World eligibility before CPU tournament setup or NPC interaction, show the requirement in Verminion settings, and report an absent tournament dialog accurately.
- Check a completed weekly target before resuming an open challenge menu and again before admission. Close the owned challenge menu on completion. Starting a weekly run from a pause now preserves the separate campaign attempt count; a campaign Resume still resets that count.
- Keep the unfinished CPU rewards mode blocked when resuming an open menu, so it cannot silently enter an ordinary challenge.
- Allow the selected Debug CPU rewards scenario to inspect the Verminion Tournament Recordkeeper's dialog once, bounded to 60 seconds. Capture its native menu through existing diagnostics and close the owned selection menu without registration, reward claims or battle admission. Tournament execution remains unavailable pending that control evidence.
- Use the existing NPC interaction distance for the Tournament Recordkeeper approach and retain a bounded diagnostic capture on timeout.
- Require the published Wind-up Gentleman roster for Stage 23 after verified Airship, Nero and Zu failures. Explain the missing Her Last Vow quest reward before admission; do not buy another unproven substitute. Save its party-withdrawing special for the final 20% with eight survivors. Live verification remains blocked by the test character's missing minion.
- Check nearby action parties for charged specials during queue waits, subject to the stage's ability conditions, and keep two Stage 23 replacement summons in flight before pursuit commands.
- Verify one Zu Hatchling purchase for 10,000 MGP and one Wind-up Nero tol Scaeva purchase for 30,000 MGP, including registration, no gil deduction and exactly-once cumulative receipts. Preserve their purchase reconciliation despite replacing the unsuccessful battle compositions.
- Enable the existing geometry-checked minimap framing for Stage 24's bounded development observation and include its map geometry in those captures. Ordinary Stage 24 admission remains blocked pending actual mechanic handling.
- Keep Stage 23's main army pursuit separate from reserve-wave orders. Sending a replacement no longer makes the older army appear to have received a fresh destination; react to smaller boss movement and verify melee contact instead of accepting a six-yalm gap.
- Match the observed signed MGP currency-icon field; retain exact native balance and offer validation. Capture bounded exchange rows on a rejected quote without submitting a purchase.
- Validate the MGP confirmation's separate item ID/name, one-item quantity and exchange-price prompt before clicking its observed Yes button. Keep unresolved reservations across reload and never repeat a submitted checkout.
- Send Stage 23 replacement waves after 15 seconds or at full capacity; let even one surviving attacker follow Twintania and refresh pursuit after a one-yalm move. The new guide roster still needs live verification.
- Verify Stage 20 with Mammet stone attackers and Wayward Hatchling defenders: explicit victory, exactly one result credit, and 1,360 HP remaining on the defended center stone. This battle adopted hatchlings from the previous opening; the complete mixed opening still needs a fresh-start test. Show this limitation and both verified vendor purchases in the standalone window.
- Verify Stage 21 with the Mammet baseline and corrected minimap framing. One explicit victory and exactly one result credit advance the campaign to Stage 22; repeated-win acceptance remains pending.
- Verify Stage 22 with Mammets on the first attempt, with all three friendly stones surviving. This accessible composition clears the stage without needing the guide's suggested extra minion; repeated-win acceptance remains pending.
- Keep Stage 24 blocked in ordinary runs. In Debug builds only, the existing character-bound Verminion reload selection can run a two-minute phase observation. Capture new native casts and field-object types as well as bounded phase snapshots; missing mechanics remain unverified and the existing timeout abandons result eligibility.
- Extend verified minimap camera control to ordinary stone stages, retaining native structure geometry checks and projection readback. Stage 20 reserves capacity for four Wayward Hatchlings across both summon queues and uses their special near enemy poppets; its complete mixed opening still needs a fresh test.
- Add a per-character minimum gil balance for minion purchases. Enforce it for the complete entry plan, reservation, submission after saving, and native confirmation; preserve it through reload and settings copies. A large cumulative cap cannot spend the reserved balance.
- Leave the challenge list through Return and the table menu through its observed Cancel entry before vendor navigation. Report rejected navigation immediately and capture one bounded shop/menu snapshot when setup stalls, keeping purchase requests behind item, price and budget verification.
- Use the existing NPC interaction distance for the Minion Trader approach; navigation can stop outside the former 2.5-yalm threshold while already within the valid four-yalm range.
- Read basic gil-shop offers from the Shop window's item-ID and price arrays, matching the existing ECommons reader. Require the expected minion name, ID and price before reserving any spending.
- Use the observed OK/Cancel purchase buttons. After reload, allow only an already-visible confirmation matching the saved one-item reservation, vendor, offer and unchanged inventory/currencies; never resubmit the shop request.
- Verify one Mammet #001 purchase for 2,400 gil, with exactly-once spending and no MGP change. Wait for the game's item-use readiness before registration so a closing shop does not immediately fail setup; retain the existing registration timeout.
- Register minions through the inventory agent using the verified bag slot. Count registration only when the existing unlock reader confirms it; dispatching an item-use request is not completion. A Wayward Hatchling purchase and subsequent registration now have positive live readback.
- Verify Stage 19 with the accessible Airship roster: one explicit victory, one result credit, and transition to Stage 20. Observe Cargo's ATK buff and background controls. Stage 20 correctly stops before admission for missing Mammet #001 with zero purchase caps; include the required cumulative cap in that blocker. Show attempts for the next uncleared stage instead of the previous cleared stage.
- Update the expected native debug path for the selected `R:\parasite\vmx` deployment (client path `A:\ff14\parasite\vmx`). Verify copying marker 196 triggers automatic reload and preserves campaign progress and zero purchase caps. All 820 tests pass; version remains 0.5.0.3.
- Let initial setup fill the three-minion entry requirement with only the missing basic Minion Trader minions, preferring owned minions and Mammet #001. Require the complete entry plan to fit remaining gil caps and funds before purchasing one item at a time through the existing receipt checks. Explain entry costs and distinguish missing minions from palette-space failures. Native execution remains unverified.
- Refresh the compiled reload marker through 195 for Debug/x64 rebuilds through `Z:\vmx.bat`, including the reviewed Stage 19 resume after manual reload; keep release version 0.5.0.3.
- Add a capped Mammet #001 purchase path at the Minion Square trader. Verify vendor, item and price, persist one reservation before submission, and require acquisition plus the exact currency deduction before recording spending. Unresolved purchases survive stop/reload/reset and cannot be resubmitted. One live Mammet transaction is verified; other vendor routes remain unavailable. Correct Baby Bat's acquisition hint to the FATE-dependent vendor at Poor Maid's Mill.
- Add a standalone Verminion window through `/vmx v`, the main window and settings, reusing existing manual actions and FULL STOP. Explain weekly modes, progress, attempt limits, purchase accounting, and each stage's minions, acquisition and verification status.
- Replace collection-specific baseline minions with city-vendor Mammet #001, vendor Baby Bat and the level-15 MSQ Wind-up Airship. Check owned requirements after registration and before admission; report missing minions or palette space without purchases. These guide-informed replacements require fresh battle verification. Block Stage 24 before admission until tower and dangerous-attack handling is implemented.
- Use a single Airship group for Stage 19's center defense and buff-phase retreat; intercept adds when the boss leaves. Account for Airships' 25-point cost and nine-unit capacity instead of treating every army as 24 cheap minions.

- Remove Verminion's OS cursor movement, global mouse injection and window activation, including diagnostic image requests. Correct the installed cursor structure's release/repeat field mismatch using observed native input behavior. Background selection, group movement, attack buffs and a complete Stage 16 victory now have runtime evidence; remaining campaign and lifecycle acceptance is pending.

- Replace the existing Verminion task with Participation, Win X, and CPU rewards choices, plus a separate Clear all challenges action. Existing configurations keep participation mode. CPU tournament execution remains unavailable pending implementation and live verification.
- Keep weekly participation, weekly victories, permanent challenge clears, run attempts, and purchase accounting separate for each character. Preserve facts across reload and weekly reset; configuration copies do not copy another character's progress.
- Credit results only after an owned admission and an explicit native result. Cancellation, timeouts, unknown exits, and duplicate result observations never create victories. Read existing participation and sequential challenge unlocks from the game.
- Withdraw a cancelled, positively owned Verminion queue and reject reload adoption of a queue without its saved admission. Persist abandonment before native withdrawal so a lingering queue cannot recreate result eligibility.
- Persist FULL STOP pauses and use the existing scheduler, task identity, ownership, cleanup and debug reload workflow. Stop winning runs at their bounded loss/attempt limit and campaign stages after three unsuccessful attempts; Resume follows strategy review.
- Route required Gold Saucer and Challenge Log unlocks through the existing single-quest integrations, reporting missing level/MSQ eligibility. Register owned inventory minions and prepare available palette slots. First-time unlock execution remains unverified on the already-unlocked test character.
- Add cumulative per-character gil and MGP purchase caps, both defaulting to zero. Prefer owned minions. Mammet and Wayward Hatchling gil purchases have verified receipts; other vendor routes remain pending. Resetting character settings preserves Verminion progress, spending, reservations and pause.
- Sample routine battlefield movement and selection snapshots at a bounded cadence, retaining paired positions plus independent opening, phase and result evidence. Capture Stage 19 native state one second after a special request.
- Observe native battlefield units, HP, statuses, structures, summoning capacity, queue state, controls and results. Verify friendly selections, issue native field orders and specials, restore temporary rendering/input changes, and reconcile a draining summon queue after reload without duplicating requests.
- Require native friendly selection before ordinary movement orders. Preserve existing attacks and result observation when late reinforcement units are obscured, then reassess at the existing strategy cadence.
- Split ordinary attackers between Arcana Stones, redirect survivors from destroyed objectives, and replace casualties with bounded capacity reservations. Baby Bats replace the earlier Succubus counter composition in critter stages; fresh clears with that replacement remain pending.
- Verify ten consecutive Stage 2 farming victories with Mammet #001 and exact stopping at a target ten above the existing weekly victory count. The final battle also confirms background controls with the game out of focus. Earlier participation testing verified no new admission when that weekly requirement was already complete.
- Record challenge clears through Stage 22. Earlier clears verified Stage 6's invulnerability adds, Stage 9's two bomb phases, Stage 12's stone defense, and Stage 15's army recovery/final burst using the earlier roster. Those mechanics remain, but the accessible replacement rosters still need fresh clears on Stages 2-18.
- Select individual members of nearby action parties using native readiness without moving them; restore the full group before movement and preserve engaged troops while probing specials. Avoid redundant orders during Stage 15's stationary final cast.
- Keep the client's frame-level inactive flag consistent with a virtual mouse sample, restoring it after the frame without changing OS window focus. Background selection, movement, Cargo and Stage 19 completion now have runtime evidence.
- Wait for native background click completion before advancing selection or movement. Preserve its hit readback through later hover frames, and use that bounded sample for the same-type selection check.
- Reframe a Stage 19 group after its first failed selection, retaining native friendly-hit verification. Verify all nine Airships reach Gate B at full HP during the first buff window and return to defend the center afterward.
- Read the existing Stage 19 camera distance before zooming so reloads do not apply six extra wheel events.
- Verify Stage 19 camera zoom through background native wheel input; use the existing minimap control when a unit or destination needs framing.
- Rally idle Stage 19 Airships beside the stone, avoiding both stone models. Refresh local targets before movement and reject enemies that leave the defended area. Observe Gilgamesh's buffs before selection/camera work and prioritize gate recovery over stale attacks.

## Unreleased - Choke-abo progression V3 (runtime acceptance pending)

- Detect a Choke-abo V3 endpoint disappearing while progression is deferred, then reassess through the normal readiness/Stop gates when it returns, even when no Ensure call occurred during the reload.
- Require Choke-abo V3 for target progression and expose owned parents/NPC permits, Grade 1-3 feed, gil/MGP reserves, and Fall back/Skip/Stop. Keep legacy Always Race behavior and existing V1/V2 protocol parsing available.
- Recognize the V3 required-supplies phase separately from optional feeding while Choke-abo owns the action.
- Track the selected Lazyparasite test character's queue/racing budget at the 09:00 UTC reset, retain consumption across reload, and split activity across the reset boundary. Test-budget exhaustion stops new test-race admissions while breeding remains eligible; a race already underway may finish. Normal user runs have no racing time cap.
- Add explicit progression Pause/Resume/Stop, saved stop state, and continuation through the existing readiness/ownership checks and manual action path. Report current pedigree, racing rank and the next-action reason. Target completion requires current rank-50 evidence from V3.
- Route missing Gold Saucer/racing/breeding unlocks through existing single-quest paths. Recognize the installed WigglyQuest IPC names, retain only the selected unlock in its priority list while owned, and clean up that entry on completion or Stop. Ordinary level/MSQ prerequisites remain explicit blockers.
- Bind new reload selections to the selected character and wait for owned UI cleanup before dispatch; FULL STOP cancels that pending dispatch.
- Reconcile the registrar's tutorial queue into the existing racing loop. Send current race-admission allowance through V3 and identify owned queues by actual racing territories; the shared Gold Saucer content type alone is insufficient.
- Resume confirmed racing/tutorial activity even when an earlier handoff lost its pending flag. Keep saved Stop gating and release tutorial movement keys on Stop, state exit and unload.
- Carry an explicit Resume through an existing race to the next Choke-abo handoff. Handle tutorial instructions using current keyboard bindings and native menu events, and exclude messages from earlier courses on a new admission.
- Queue pedigree progression from the current location after feeding; avoid the manual batch's unnecessary return-home logout transition.
- Select the observed Gold Saucer/Sagolii Road controls, verify native roulette 18 and reject mixed or unrelated selections before Join/Commence. Include this exact queue in allowance accounting and cancellation.
- Confirm the selected row's checkbox before Join, recognize the initial InDutyQueue state, and leave race results through the native LeaveButton with closure verification.
- Persist allowance activity only after native queue admission, clear its sample at activity end, and exclude result display and travel from reload reconciliation. Do not overwrite an unchanged allowance on unload.
- Reassess through the existing continuation path when Choke-abo's V3 endpoints return after a reload; keep saved Stop and ownership gates in effect.
- Recover an owned covering confirmation through normal Resume using V3 evidence that verifies its selected stock, parent window and fee. Permit character-settings initialization during that exact owned interaction while retaining Stop and competing-automation gates.
- Preserve version 0.5.0.2 and unrelated work. Isolated Debug builds and focused decision checks do not establish live queue cancellation, reload/resume, breeding or gameplay acceptance.

## Unreleased - Register Registrables queue creation

- Read registration state through Dalamud's unlock service and managed item rows so unloaded native EXD rows no longer abort queue creation. Use the same reader before item use and during registration verification; require loaded player data, available UI state, and a valid unlockable item, with explicit failures for missing data or exceptions.
- Preserve inventory order, personal-list selection, duplicate handling, seven-second verification, and three item-use attempts. Remove the obsolete native-result decoder and its tests; keep version 0.5.0.1.

## Unreleased - Deep Duck FULL STOP in Misc Commands

- Send `/dduck stop` first in the Misc Commands startup and Send now bundle to stop Deep Duck automation, and show it in the configuration command list. Preserve the existing Misc Cmd toggle and applicable run-start timing.

## Unreleased - I393 character setting filter

- Add a character-list filter for enabled settings such as Fishing and nag your mom. Keep Default Config and the editing selection intact; reset to All characters when the configuration window closes.

## Unreleased - Refill Listings retainer dialogue cleanup

- Advance greeting and farewell dialogue only while Refill Listings owns a retainer session. Wait for dialogue readiness and observed UI closure before continuing or releasing AutoRetainer, preserving the retainer list between targets and closing it at final cleanup.
- Retain dialogue ownership through failure, cancellation, and suppression recovery; clear it after closure, character changes, or Full Stop. Preserve confirmation safeguards, cleanup pacing, handoff settlement, saved settings, and version 0.4.0.14.

## Unreleased - I388 FC Buff Refill stock count

- Count only current FC action list entries so stale row text cannot inflate Seal Sweetener II stock or shorten a refill. Accept an empty list as zero stock, fail unreadable current entries, and preserve activation row indices.

## Unreleased - I417 Stylist replacement-equipment confirmation

- Accept the ready OK/Cancel prompt while polling a VERMAXION-started Stylist update so Stylist can finish saving the gearset; preserve native equipment's busy protection and existing update timing.

## Unreleased - I384 Current Job Equipment after Stylist

- Complete Current Job Equipment as soon as an accepted Stylist update reports idle, without an extra save-verification wait or duplicate native equipment pass. Fail on Stylist polling errors or busy timeout; preserve native fallback when Stylist cannot start, its overlap protection, and native save verification.

## Unreleased - Refill Listings gil withdrawal

- Add a default-on Refill Listings suboption that enables AutoRetainer gil withdrawal for the current character's retainers on login/reload and at refill start. Set withdrawal mode while preserving each retainer's percentage and unrelated settings; save through AutoRetainer only when a setting changes. Disabling the suboption stops applying it without undoing AR settings.

## 0.4.0.11 - Registrable inventory default upgrade

- On the first successful load after upgrading, set every saved account's default profile and character profiles with Register Registrables disabled to `All unregistered registrables discovered in inventory`. Preserve enabled character profiles' source choices, all enablement checkboxes, personal lists, and unrelated settings.
- Save the upgrade and its completion flag together through the existing atomic account writer. Failed writes leave the upgrade incomplete; new accounts are marked complete on their first save. Later source changes remain saved, including changes on disabled profiles, and the upgrade remains available when skipping directly to a later version.
- Advance the project, plugin/repository manifests, versioned download URLs, and release workflow fallback to `0.4.0.11`.
- Verification: all 66 targeted registrable and account-persistence tests pass, including four migration cases and new-account save coverage. The isolated Debug x64 plugin build succeeds with only the existing PInvoke.User32 NU1601 warning; version metadata and download URLs validate.

## Unreleased - Fishing display and task handoff fixes

- Start Global Fishing collapsed while retaining ImGui expansion memory.
- Restore VERMAXION's YesAlready pause entry if it disappears during work or cleanup, preserve other plugins' entries and Ocean Fishing's bait-shopping exception, and cover the remaining manual task buttons with the existing pause wrapper.
- Reuse the last task's two-second settlement for final handoff, retaining the final blocker check and normal settlement if a new blocker appears. Stylist timing is unchanged.

## Unreleased - Stable Dalamud builds

- Download stable Dalamud latest.zip and remove the obsolete pinned-version message. Keep the plugin-only build, plugin version 0.4.0.8, action versions, and release behavior unchanged.
- Verified workflow YAML and run-block syntax, the existing Release x64 restore/build commands against Dalamud 15.0.3.5, and nonempty ZIP/JSON packages with matching versions. The build passes with the existing PInvoke.User32 NU1601 warning. GitHub verification awaits publication.

## Unreleased - Feature sync and release recovery

- Keep one Register Registrables sync control beside the scheduling checkbox. It copies scheduling enablement, source choice, and an independent personal list to each character; character default matching and Use default cover the same three settings. Remove the separate source/list sync controls and source explanation.
- Apply row and all-character defaults, fishing-stock row/catalog defaults, and setup-wizard bulk sync immediately without confirmation. Preserve the existing save paths, completion-history behavior, and target-automation pause handling. Individual character reset/delete, task reset, and direct PvP enable warnings retain their existing confirmations.
- Verification: 110 existing registrable, persistence, UI/wizard, fishing-stock, and Choke-abo policy checks pass. A focused check compiles the production copy/default-matching callbacks in memory and passes 12 scenarios covering each feature field, independent character lists, preserved unrelated state, and no registrable Use default warning; production syntax confirms one control and immediate bulk sync. The Debug x64 build through `Z:\vmx.bat` succeeds with matching Dalamud 15.0.3.5 references and only the existing PInvoke.User32 dependency warning. Live UI interaction was not performed. Tests, workflow, and version `0.4.0.7` remain unchanged.
- Recover release `v0.4.0.7` using only GitHub's release-job rerun operation. The first retry failed with `Error creating asset temp dir`; after inspecting that failure, the next retry succeeded without a workflow change. Attempt 3 of run `35266275538` reused the original build artifact and published against commit `2729f131e498ed6813ee819b3b7f932d53310f86`, with `latest.zip` (1,170,204 bytes) and `VERMAXION.json` (887 bytes), both uploaded. This recovered release contains the existing commit, not these uncommitted sync edits; GitHub Actions did not run tests.

## Unreleased - Registrable unlock detection and default source

- Decode native registration result 2 as unregistered and registrable, and result 1 as registered. Other results, unavailable native components, and exceptions fail closed with the actual result or failure detail in existing logging.
- Default new configurations and missing saved source fields to inventory discovery. Preserve explicit saved source choices and personal lists, manual starts, filtering, seven-second verification, the three-attempt limit, and FULL STOP behavior.
- Add native-result regression coverage, extend source/default persistence coverage, and advance the startup attempt marker without changing release versions.
- Verified with 191 targeted registrable, recovery, catalog, and persistence checks and a Debug x64 build through `Z:\vmx.bat` using Dalamud 15.0.3.5 references. The build retains the existing PInvoke.User32 dependency warning.
- Free to Play 4 loaded marker `registrables-native-unlock-20260917-02` at 15:28:09 on 2026-09-17 and dispatched once after character registration. All eight queued items, including Ramuh Crystal, verified successfully by 15:29:34 with no retries, skips, or exhausted items. Native UseAction returned false for these requests, producing existing warning messages, but the subsequent unlock checks confirmed every registration.

## Unreleased - Native command string lifetime

- Use the native UTF-8 string constructor for command text and free the allocation in a finally block after chat dispatch, including failures. This fixes missing termination and cleanup found during the patch 7.56h compatibility review; command routing and task logic remain unchanged.

## Unreleased - Register Registrables manual runs and source settings

- Group inventory discovery and the personal list as two source choices under the existing scheduling checkbox, with Configure list beside the personal-list option. Preserve saved selections, lists, defaults, and character overrides; source controls remain usable with scheduling off.
- Route dashboard Run and saved debug reload attempts through the same manual start, bypassing only scheduled enablement. Share source checks so inventory discovery accepts an empty list while personal-list mode explains its empty-list blocker.
- Show the selected source and service progress or failure. Report verified registrations, skipped or exhausted items, and no eligible items separately. Preserve filtering, unlock checks, seven-second verification, the three-attempt limit, and FULL STOP cleanup; emit a distinct attempt marker in existing startup logging without changing versions.

## Unreleased - Refill Listings native row selection

- Resolve each withdrawal from the current sell-list row's native inventory slot, validating row bounds, numeric values, unique occupied slots, and the intended item's quantity and quality. Wait for addon readiness within the existing timeout; invalid mappings use existing failure cleanup.
- Report the native row in existing withdrawal diagnostics without an inventory-order fallback. Preserve callbacks, selection rules, pacing, withdrawal verification, inventory cutoff, and AutoRetainer handoff. I353 closed after Account 1 verification: all remaining selected listings withdrawn, retainer UI closed, and AutoRetainer suppression released.

## Unreleased - Refill Listings withdrawal diagnostics

- When the saved debug reload task is Refill Listings, log withdrawal dispatch and outcomes with the planned slot/item/quantity/quality, native sell-list row, context-menu readiness/ownership, selected entry and callback arguments. Compare listing snapshots by item/quantity/quality counts, including changes to other listings, and distinguish unreadable inventory from a readable empty inventory.
- Capture failure evidence before progress resets; diagnostic read failures preserve the existing cleanup path. Withdrawal callbacks, selection, pacing, inventory cutoff, and acknowledgement checks are unchanged.

## Unreleased - Refill Listings failure handoff

- Reset the owned bell helper when Refill Listings fails. A failed bell-opening task can now finish the existing UI cleanup and handoff checks instead of leaving AutoRetainer held indefinitely by an abandoned active helper.

## Unreleased - PvP route enable warnings

- Show Frontline and Rival Wings checkboxes in red in account-default and character settings. Require a Yes/No warning before enabling either route; disabling remains immediate.
- Include route warnings in default-copy confirmations, including character reset, row/all-character sync, and setup-wizard bulk apply. Cancel pending actions on No, dismissal, window closure, or account/profile changes. Keep acceptance in memory with no saved setting or scheduled-run popup.

## Unreleased - GitHub Actions plugin build

### Fixed

- Build only the VERMAXION plugin project in GitHub Actions so releases do not require the sibling mom repository used by offline tests. Keep the solution and tests available locally.

## Unreleased - nag your mom window cutoff

### Fixed

- Pass each batch its local window's closing UTC timestamp, including overnight windows. Block starts at the cutoff and visibly require mom queue-deadline support; never fall back to legacy starts for scheduled work.
- After mom confirms expiry and queue/match cleanup, complete the mom task for that cycle and skip remaining routes. Credit only observed completed matches, once, without filling daily caps or changing character settings. Keep withdrawal blockers, task settling, and AutoRetainer handoff ownership intact.

## Unreleased - I333/I334/I338 equipment, Fashion Report, and return travel

### Fixed

- Use Stylist for Current Job Equipment with exact gearset-save verification and the existing native fallback. Block native equipment while Stylist is busy or a dispatched update cannot be confirmed idle.
- Complete Fashion Report after one judging, retaining result-window closure and weekly completion handling.
- Add shared per-character return settings for mom/dad, enabled by default with `/li fc`. Send one single-line slash command before each new request, require observed travel and two stationary seconds with Lifestream and vnav idle, and fail through existing cleanup after three minutes without retrying.

## Unreleased - Ocean Fishing registration acknowledgement

### Fixed

- Wait for a fully ready Dryskthota menu and observed dialog progress before completing boarding or route selection. Compare menu contents across sparse updates, preserve localized boarding/embark checks and route preferences, and retry an unchanged recognized menu up to eight times with five seconds between attempts and after the final attempt. Retain queue recognition, the registration deadline, and existing failure cleanup.
- Increase Ocean Fishing startup travel to eight total attempts within the existing travel timeouts and registration deadline.

## Unreleased - nag your mom rank checking

### Fixed

- Let Test Series Rank finish through framework updates while idle or with windows closed. Reuse a pending request and poll mom's read-only status every two seconds; keep loading distinct from IPC errors and cancel pending tests on Stop, logout, character change, or disposal.
- Let mom own the Casual CC rank-25 gate and suspend the task watchdog during its rank wait. Preserve the selected reload task and normal run dispatch.

## Unreleased - I332 reload debug task

### Added

- Add `/vmx debug` with one saved task selection for the next plugin reload. After character registration, consume one attempt, run existing FULL STOP cleanup, refresh dashboard availability, and invoke the existing manual action through its normal wrapper. Keep configuration-only stubs unavailable and preserve task prerequisites and scheduling.
- Show pending, dispatched, or blocked status in the debug window and existing logs, with no debug retry. Keep the checkbox selected after an attempt; unchecking or replacing it cancels pending startup, while FULL STOP cancels this reload's pending attempt without clearing the saved selection.

## Unreleased - I329/I330/I331 travel, listings, and task settings

### Fixed

- Retry failed Ocean Fishing startup travel up to three total attempts, resetting the Limsa-to-dock route and rechecking preparation within the existing registration deadline. Bound stalled aethernet waits and cancel only owned travel before retrying.
- Let Refill Listings wait for its context menu within the existing twelve-second timeout after dispatching the item-row callback once; retain detailed diagnostics if the menu never opens.
- Show Settings beside every configurable task in both dashboard views, opening its configuration section for the current or last loaded character in this session and selecting that character's account. Disable these links until a character is known.

## Unreleased - Retainer ownership and refill recovery

### Fixed

- Maintain verified AutoRetainer suppression throughout Before-AR work and retainer cleanup, retaining the two-second recovery throttle. Wait for queued AutoRetainer work to drain before retainer actions, recheck after Lifestream routing, and preserve the formal After-AR completion handoff.
- Run manual Refill Listings through the single-task engine path. Keep suppression through verified bell closure and the handoff quiet period, releasing only VERMAXION's current lease before the next-login arm callback.
- Resume interrupted refills by returning to the retainer list, reselecting the current retainer, and rescanning live rows. Preserve original Random selections and remaining counts, reconcile pending withdrawals against matching item/quantity/quality counts, and retain interrupted step time limits. Clear transient recovery state on completion, Full Stop, or character change.
- Recognize the localized buyback prompt from Addon row 215 during retainer cleanup, confirm Yes once per visible dialog, and wait for its UI transition. Use the localized Quit entry; leave unrelated or unreadable confirmations untouched with a blocked status. Intermediate exits return to the retainer list; final and inventory-limit exits close the entire bell session.

## Unreleased - Ocean Fishing recovery and inn parking

### Fixed

- Add global Fixed locations, Continuous rail, and Spacing mode radio controls beside the Ocean Fishing provider. Fixed locations defaults to an independent random choice among 32 built-in positions; Continuous rail samples the existing ranges. Neither random mode uses passenger assignment, reserved slices, or nearby-player clearance. Spacing mode retains passenger assignment and spacing explicitly.
- Persist the new positioning choice, default missing or invalid values to Fixed locations regardless of legacy rail settings, and lock controls during active Fishing runs.
- Pause placement during the boarding lobby and transitions, retain arrival/facing/path-stop verification, and allow at least two minutes before exhausting positioning retries. Only Spacing mode retains the post-arrival player-clearance check.
- Recover from the English full-inventory game error by attempting an onboard sell and returning to the saved fishing position; hand off to result handling if the voyage ends. Require the ErrorMessage channel, no player sender, an active Ocean Fishing duty, and VERMAXION provider ownership; ignore identical player chat and duplicate recovery triggers.
- Allow character-select recovery to finish during fishing relogs while retaining the registration deadline.
- Release the final AutoRetainer handoff while logged out when fishing is inactive, without bypassing other safety blockers.
- Recognize the full inn catalog, yield idle parking to AutoRetainer, and leave already-parked characters in their inn.
- Omit character identity from the roster-assignment diagnostic.

### Local correction verification

- Focused fishing/lifecycle checks passed 311/311; the full native suite passed 706/706. Coverage includes production configuration save/reload, all three positioning choices, missing/invalid/legacy settings, random-mode independence from spacing state, occupied-destination regression, inventory-message origin and provider ownership, and relog/handoff boundaries.
- The x64 Release build succeeded with zero errors and the existing PInvoke.User32 version-resolution warning. Git whitespace checks passed. Vendor return, voyage completion during recovery, and inn-parking ownership were reviewed in source; no new live-client testing or deployment was performed.

### Contributor verification (PR #6, before these corrections)

- The full native suite passed 671/671, including an independent rerun. Regressions check roster-order-independent assignment, unclaimed fallbacks, geometry-based clearance, the minimum retry interval, inventory-recovery decisions and relog/handoff policies; source-wiring checks cover chat delivery, inn-parking guards and diagnostic privacy.
- An isolated x64 Release build succeeded with zero errors using cached packages. NuGet source/vulnerability checks were unavailable, and the existing PInvoke.User32 version-resolution warning remains.
- These results verify the tested policies, wiring and compilation, not full in-game acceptance.

### Observed live behavior (2026-09-03)

The PR contributor checked existing deployment logs after the build, without starting new runs. The contributor reported that the inspected deployed build's runtime source matched the original PR except for the removed identity diagnostic, and that loaded module identity matched the inspected disk build across all sampled clients. These observations predate the positioning-mode and inventory-message corrections above.

- Historical validation: the contributor reports that these features have worked live in previous versions. Paths absent from the current sample are not newly re-exercised here; this does not mean they have never worked. That earlier-version confirmation is separate from the directly inspected observations below.
- Two retained fishing sequences latched settled passenger rosters, reached their assigned built-in spots, acknowledged fishing after one paired start attempt, completed the duty, and settled the result screen. One explicitly held positioning for 28.244 seconds during the lobby with no cast sends or destination selections; later route transitions retained the movement lock.
- Retained logs contain 10 idle-inn entry requests, 23 in-inn/AutoRetainer-enable confirmations, 1,265 normal AutoRetainer finish signals and 1,265 engine continuation messages. These are aggregate event counts, not individually paired events, distinct characters or proof that the logged-out handoff edge case ran.
- Limits: the two positioning samples had only two and four passengers. Contested fallback, simultaneous multi-client assignment, retry exhaustion, full-inventory recovery, character-select timeout extension and logged-out final handoff were not revalidated by this sample. Log rotation and size caps limit coverage; silence is not a failed run. No new deployment or forced failure test was performed for the anonymised candidate.

## 2026-08-31 - I280/I281 Dashboard pause and dialog readiness

### Fixed

- Dashboard Run actions now hold the VERMAXION YesAlready pause for their manual-service lifetime, while policy-guarded Yes/No handling waits for a ready dialog before reading its prompt.

## 2026-08-30 - Ocean Fishing hold commitment and FC buff stock/travel

### Added

- Added the default-off per-character `Maintain configured Seal Sweetener II stock target` setting to FC Buff controls, account-default propagation, and the existing setup wizard. When enabled, the configured purchase quantity becomes the final stock target and only the live shortfall is bought, including one replacement before a VERMAXION activation.

### Fixed

- Scheduled Ocean Fishing logout now overrides every configured return after cleanup and lifecycle restoration. Once its hold is persisted, later checkbox changes no longer cancel the automatic wake, login, and fishing handoff; the global master and Main Window `FULL STOP` remain cancellation paths.
- Maelstrom FC buff travel now recognizes canonical `/li gc` completion in territory 128, while preserving the continuous eight-second settlement before Quartermaster pathing. Ocean Fishing retains its separate territory-129 Limsa route.
- Manual FC Buff refill now owns a YesAlready pause, caps stock targets to the Free Company rank's inactive-action capacity, and fires each purchase callback only once before waiting for VERMAXION's validated confirmation.

## 2026-08-30 - I259/I260 Jumbo Cactpot recovery and Mini requirements

### Fixed

- Jumbo broker and cashier travel now uses `/li Cactpot` without a forced-jump loop, reconciles authoritative cashier exhaustion against stale payout counts, and continues into the three-ticket broker purchase when due; Mini Cactpot now reports its actual Lifestream `/li saucer` and vnavmesh requirements without Teleporter.

## 2026-08-29 - I256 Chocobo repeat queue selection

### Fixed

- Chocobo Racing now reselects row `10` before Join on every race attempt, preventing later attempts from joining the CFC anchor duty, The Whorleater.

## 2026-08-29 - I255 Gold Saucer route resets

### Fixed

- Mini Cactpot, Jumbo broker and cashier, and Fashion Report starts now reset through `/li saucer`; during Jumbo broker and cashier travel, VERMAXION again jumps every 500 ms until within 10 yalms of the destination.

## 2026-08-29 - I253/I254 Jumbo travel settlement and unlock blockers

### Fixed

- Jumbo Cactpot broker and cashier routes now wait for Lifestream to be idle and for territory 144 and player availability to remain continuously settled for eight seconds before starting ground navigation.
- Enabled Mini Cactpot, Jumbo Cactpot, and Fashion Report tasks now show the existing red Blocked prerequisite state when `Scratch It Rich`, `Hitting the Cactpot`, or `Passion for Fashion` is incomplete, before cadence, route, or availability checks.

## 2026-08-29 - I250 offline-hold human test controls

### Added

- Global Fishing settings now open by default and state the scheduled Home/Inn prerequisite; Advanced test controls adds bounded main-menu logout and full next-gate Ocean Fishing hold actions using the existing coordinator paths.

## 2026-08-28 - Shared ground-navigation recovery

### Changed

- Centralized every VERMAXION ground movement and stop through VNavmeshIPC, which now suppresses healthy duplicate destinations and performs one jump plus one reissue only after a 12-second stall without 0.5 yalms of progress; Fashion Report and Cactpot no longer run separate recovery loops.

## 2026-08-28 - I243 progress-gated Fashion Report navigation

### Changed

- Fashion Report now keeps a healthy Masked Rose vnavmesh path instead of replacing it every five seconds; a jump and fixed-route retry occur only after player movement remains below 0.5 yalms for 12 seconds.

## 2026-08-28 - I242 default-off FC Buff activation

### Added

- Added the per-character `Allow VERMAXION to activate Seal Sweetener II` checkbox to the existing FC Buff controls and setup wizard. It defaults off for new and legacy configurations and follows character cloning and account-default synchronization.

### Changed

- FC Buff Refill still reconciles live Seal Sweetener II stock and uses the existing purchase flow when stock is empty. With activation disabled, positive stock completes without opening the activation menu, consuming a buff, or decrementing the VERMAXION stock ledger; explicit opt-in retains the verified activation path.

### Verification

- Added one focused regression for default-off configuration propagation, forced reconciliation, zero-stock purchasing, positive-stock no-activation, and preserved opt-in activation. The full suite, packaging, publication, clients, and live testing remain outside I242 scope.

## 2026-08-28 - I237 Choke-abo breeding-aware racing

### Added

- Added per-character Chocobo automation mode and Target Pedigree settings: Always Race by default, target pedigree G9, retirement rank 40, and preferred feed Grade 3. Defaults, character cloning, and account-default copying preserve all four values without silently normalizing corrupt saved ranges.
- Added strict built-in-JSON clients for `ChokeAbo.Breeding.EnsureTargetCycle.V2`, `GetTargetCycleStatus.V2`, and `PauseTargetCycle.V2`. Version, unsigned Content ID, request ranges, required response fields, UTC eligibility, and known phases fail closed; V2 never falls back to V1.
- Added current-character Choke-abo phase, racing block, readiness, game-action, reason, and covering-eligibility status to the existing Chocobo configuration area.

### Changed

- Always Race retains the fail-open `ChokeAbo.Breeding.ShouldBlockRacing.V1` behavior and makes no V2 calls.
- Target Pedigree invokes Ensure at the real start boundary and after each completed race. VERMAXION retains the active task while Choke-abo owns immediate navigation/UI/purchase/feed work, resumes racing when yielded, and continues the ordinary race batch without further breeding calls once the target racer is ready.
- Stable Target Pedigree waits and blocks use a distinct deferred terminal result, allow unrelated queued tasks to continue, and write neither completion nor failure timestamps. Only a completed configured daily race batch uses the existing daily completion fields.
- Disabling active target racing, changing it to Always Race, global stop, and plugin disposal request a best-effort Choke-abo pause without blocking Full Stop or Always Race.
- Exact retirement, covering, fledgling-selector, and adoption behavior remains capture-blocked in Choke-abo Stage 1; no live target-cycle acceptance is claimed.

### Verification

- Focused target-cycle and existing lifecycle policy coverage passes 60 tests. The Debug x64 VERMAXION project builds with zero errors and only the existing `PInvoke.User32` NU1601 warning. Packaging, publication, client control, and live-game testing were not performed.

## 2026-08-28 - I236 scheduled Ocean Fishing offline hold

### Added

- Added the default-off global `Log out between scheduled Ocean Fishing voyages` setting and a persisted hold record containing its phase, completed/next registration times, snapshotted startup gate and wake time, logout/wake attempt times, and AutoRetainer multi-mode restoration ownership.
- After an automatically scheduled voyage completes a verified Home or Inn return and `FishingRunLifecycle` finishes restoring AutoHook, AutoRetainer multi-mode, and YesAlready, the hold disables AutoRetainer multi-mode, sends `/logout`, confirms the ready Yes/No dialog, retries every five seconds, and waits offline until the snapshotted configured startup gate.
- Wake restores AutoRetainer, requests one guarded first-character bootstrap login, waits for stable world readiness and character registration, then invokes the existing fishing startup coordinator with a dedicated scheduled-wake trigger. The existing candidate queue and relog coordinator still choose the eligible fisher.

### Changed

- Intentional holds suppress ordinary character-select recovery, window watching, fake-ready nudges, idle inn parking, AutoRetainer postprocess requests, and Before-AR startup. Disabling the feature or global master, and Full Stop, cancel the hold and restore AutoRetainer without forcing a login.
- A logout that does not complete within 45 seconds is treated as a successful voyage with a warning: AutoRetainer is restored, the hold is cleared, and the character remains logged in. Manual/test runs and returns other than Home or Inn never create a hold.
- Global Settings now retains its existing controls inside three collapsed groups: Display & DTR, Automation & Recovery, and Fishing. The account/character settings and Main Window window-watcher control are unchanged.

### Verification

- The focused Debug x64 offline-hold and protected Ocean Fishing regression command passes 14/14 tests, including default/legacy configuration, scheduled/manual and Home/Inn boundaries, future snapshotted wake calculation, persisted-phase resume, ordinary-automation suppression, one wake, cancellation, logout timeout restoration, return settlement, paired start cadence, and permanent movement lock.
- The Debug x64 plugin build with `--no-restore` succeeds with zero errors and only the existing `PInvoke.User32` NU1601 resolution warning. The full suite, packaging, release flows, and live clients were not run; title-screen logout/wake/bootstrap acceptance remains explicitly not tested.

## 2026-08-27 - Ocean Fishing providers, route families, and dependency readiness

### Added

- Added an enabled-by-default persisted global automation master, controlled by the Main Window `Enabled` checkbox and `/vmx on|off`. It blocks new automatic entry points while preserving per-character automation gates, manual controls, and already-owned cleanup/recovery.
- Added one global Ocean Fishing provider choice. `VerMAXION + AutoHook` remains the compatibility default and retains the existing placement, bait, facing, `/ahstart`, `/ac cast`, and recovery path. `AutoHook AutoOceanFish` gives AutoHook all in-duty fishing while VERMAXION retains preparation, registration, result handling, cleanup, and return.

### Fixed

- The task dashboard continues to display `Teleporter` while resolving readiness through the verified `TeleporterPlugin` internal name.
- Ruby-route registration now accepts the completed Thavnair embark question when it is followed by the Endwalker eligibility warning, while still rejecting route text without `?`.
- I212: FC Buff refill now recognizes active Seal Sweetener II/III by live status strength and uses the enabled localized context-menu action, completing only after activation is verified.
- I227: The FC Buff rank 1-7 shortcut now records daily, weekly, and monthly completions at the configured cadence. Every AR uses the next daily reset only while the FC remains rank 1-7; rank 8+ and unknown ranks retain ordinary Every AR behavior.
- I232: Restored the configured Casual CC series-rank-25 gate before mom dispatch and added a read-only dashboard/chat series-rank test.
- I234: Low-inventory Refill Listings completion now closes child retainer surfaces while preserving the retainer list.

### Changed

- Provider changes now persist AutoHook's `AutoOceanFish` setting immediately, and every Fishing run verifies the same alignment before taking lifecycle ownership. The AutoHook-owned provider also enables AutoHook before any relog or duty entry. An unavailable Boolean setting or static `Save()` surface blocks startup with an actionable status; the aligned `AutoOceanFish` value is not restored after the run.
- Ocean Fishing route selection now uses the game's two dialog families instead of localized route-name matching: Indigo selects entry 0 and Ruby selects entry 1 for Ruby Sea, Thavnair, and Unknown Island destinations. Legacy serialized Thavnair preferences behave as Ruby and are hidden from both selectors; unavailable requested entries fall back to entry 0.
- The task dashboard now reports `Ready`, `Missing`, or `Needs setup`. Fishing reports provider drift; Mini Cactpot, Jumbo Cactpot, and Fashion Report accept either enabled TextAdvance or XA Slave Skip Dialogue; required Saucy checks configuration accessibility. Reporting remains informational except that Fishing refuses to start when provider synchronization fails.

### Verification

- The focused I227 FC-buff recovery matrix passes 28/28 tests across ranks 1, 7, 8, 30, unknown rank, and all four cadences. A fresh Debug x64 `--no-restore` plugin build succeeds with zero errors and only the existing `PInvoke.User32` NU1601 warning.
- A fresh Debug x64 `--no-restore` plugin build for the global-master and dependency-name fixes succeeds with zero errors and only the existing `PInvoke.User32` NU1601 warning. The existing Ruby/Thavnair matcher and regression remain unchanged; no tests or live-client checks were run for these narrow fixes.
- The focused provider, reflection, route, ownership, and dependency regression set passes 30/30 tests.
- The focused `FishingPolicyTests.RegistrationEmbarkPromptAcceptsRouteSpecificEnglishPrompt` regression passes 1/1. A fresh Debug x64 plugin project build succeeds with zero errors and only the existing `PInvoke.User32` NU1601 dependency-resolution warning.
- The full suite, live clients, packaging, deployment, and release workflows were not run.

## 2026-08-26 - Ocean Fishing route and aethernet ownership

### Changed

- Ocean Fishing now honors global or per-character Indigo, Ruby, and Thavnair route preferences with a safe first-route fallback, while Arcanists' Guild aethernet travel remains movement-exclusive and falls back directly after a stuck window.

## 2026-08-25 - FC rank guard, Fishing conflict warning, and task dependencies

### Changed

- FC Buff refill now completes without purchase work for Free Company ranks 1â€“7, while unknown ranks preserve the existing flow.
- Enabling Fishing now warns when AutoHook's AutoOceanFish setting is active, with direct settings access and a persistent opt-out.
- The task dashboard now shows informational loaded-plugin dependency readiness without changing task eligibility.

## 2026-08-24 - Scheduled FC Buff refill and settled GC arrival

### Added

- Added per-character Every AR, daily, weekly, and monthly FC Buff cadence, including configuration and setup-wizard controls plus an explicit cadence-state reset. Existing and new configurations remain on Every AR by default.

### Fixed

- FC Buff completion now stamps scheduled cadence only after success, including when Seal Sweetener II is already active; failed runs remain due and manual runs continue to bypass cadence.
- FC Buff GC travel now waits for the expected territory, a completed zone transition, an available player, and idle Lifestream before Quartermaster navigation or a teleport retry.

## 2026-08-22 - Arcanists' Guild aethernet stall recovery

### Fixed

- Ocean Fishing now waits on its own aethernet window and, if it remains visible for 10 seconds, closes it, cancels Lifestream, stops vnavmesh, and retries within the existing navigation timeout.

## 2026-08-22 - Opt-in Ocean Fishing window watcher

### Added

- Added the disabled-by-default `Actively check for Ocean Fishing windows without AR pre/post process` checkbox to the fixed top of the Main Window. It starts the existing Ocean Fishing coordinator during an open startup window without waiting for an AutoRetainer pre/post process.

### Changed

- Window-watcher starts use the existing candidate order, startup guards, relog and recovery paths, configured return destination, and voyage behavior. Manual and AutoRetainer post-process starts remain unchanged and share the same per-window deduplication.

### Verification

- Reviewed the complete source diff and exact-scope searches. Automated tests, builds, packaging, deployment, and live-client verification were not run by request.

## 2026-08-20 - Complete UI/UX review implementation

### Added

- Added a saved global `Auto width the columns` setting, enabled by default, with immediate save and guidance for automatic versus manual task-table sizing.
- Added a readiness-first automation dashboard with `Due now`, `Blocked`, `Scheduled later`, and `Complete` sections, written state labels, local next-eligible times, owner/cadence context, direct blocker recovery where configuration can help, and collapsed advanced diagnostics/test controls.
- Added persistent configuration-scope context, row-level account-default comparisons, differing-character counts, immediate single-character `Use default`, and named-scope confirmations for propagation, reset, and delete actions.
- Added explicit Before AR and After AR task-order lanes with lane-local movement, explicit phase changes, and inline cadence, ownership, and blocker details.
- Added setup-wizard field-impact previews and separate account-default versus confirmed all-character apply actions. Fishing previews include every changed stock row.
- Added personal registrable-list search and validated import previews with accepted, duplicate, unknown, invalid, added, and removed counts. Import, Clear All, and default-list replacement now mutate only after confirmation.

### Changed

- Corrected the Main Window to keep its identity, readiness, recovery, and primary actions fixed above exactly one scrolling body. The task table no longer owns a nested scrollbar or forces an empty minimum height, so short Favorites views do not reserve a blank table area.
- Replaced the multiline six-column task table with a single-line `â˜… | Task | When | Type | Actions` layout. Compact local timing and owner/cadence codes carry full legends in header tooltips, while each task tooltip retains its complete status, blocker, maturity, schedule, and disabled-action context without increasing row height.
- Automatic task-column sizing now fits the compact columns to their contents, assigns the remaining width to Task, and prevents divider dragging. Disabling it restores the shared, natively persisted manual layout for All Tasks and Favorites.
- Configuration, task-order, wizard, and registrable-editor layouts retain their stretch/scroll tables, wrapped explanations, stable action columns, and explicit empty/error states at their existing minimum sizes.
- Configuration recovery selects the active character, opens the correct tab and section, and scrolls it into view. Runtime-only blockers remain informational.

### Verification

- The focused `UiUxPolicyTests` class passes 18/18 tests, including fresh and legacy automatic-width defaults. The complete Debug x64 suite passes 538/538 tests.
- The Debug x64 solution build succeeds with zero errors and only the existing `PInvoke.User32` NU1601 dependency-resolution warning. Manual checklist verification remains the user-operated and pending.

## 2026-08-20 - Favorites and independent Refill Listings pacing

### Added

- Added global saved Favorites for catalog automations. The main window now defaults to `All Tasks`, provides a flat `Favorites` tab using the same task status and run actions, and keeps manual utilities and test controls in `All Tasks` only.
- Added an independent Refill Listings inter-item delay, defaulting to 250 ms and clamped to 0â€“2000 ms. It is used only after a listing withdrawal is verified and before the next listing is selected.

### Changed

- Refill Listings snapshots both pacing settings when a run starts. The existing action delay remains exclusive to ordinary menu and click pacing; navigation, verification polling, retries, timeouts, settlement, and closing are unchanged.
- Expanded the UI/UX guide with implementation status while retaining every P0/P1/P2 recommendation for the complete follow-up pass.

### Verification

- Focused favorites and Refill Listings pacing policy coverage passes 8/8 tests, including null, duplicate, unknown, and retired favorite IDs, independent clamping, ordinary click pacing, successful verification, and failed-verification polling.
- Focused catalog, equipment-timing, favorites, and Refill Listings pacing coverage passes 36/36 tests. The complete Debug x64 suite passes 520/520 tests.
- The Debug x64 solution build succeeds with zero errors and only the existing `PInvoke.User32` NU1601 dependency-resolution warning. Live-client verification was not performed.

## 2026-08-18 - Gearset bootstrap and narrow post-process utilities

### Added

- Added a bounded native bootstrap for missing unlocked class/job gearsets, including exact current-job anchoring, owned-mainhand selection, recommended-equipment timing, exact save verification, and manual controls. Gear Updater also uses optional Stylist IPC with its existing native path as the fallback.
- Added disabled-by-default current-character Allied Society automation through Questionable Companion and one-shot After-AR parking with Home, Limsa, Free Company, Inn, Workshop, and validated custom `/li ...` destinations.

### Changed

- Added one absolute Refill Listings action delay, defaulting to 250 ms and clamped to 0â€“2000 ms, for ordinary listing action pacing.
- Existing Current Job Equipment, Seasonal Gear, Ocean Fishing, and W40 behavior remain on their prior paths.

### Verification

- Static acceptance review covered default compatibility, native timing, job/content and save drift, unsafe/full/missing-equipment failures, Stylist fallback, and invalid parking/Allied selections.
- The single permitted Debug x64 plugin build reached compilation and reported one `uint`-to-`int` argument error in unlocked-job discovery. The direct cast was applied afterward, but the final source was not rebuilt under the one-build limit. Automated tests and live-client actions were not run; runtime behavior remains untested.

## 2026-08-08 - Character-select stall recovery

### Added

- Added the enabled-by-default global `EnableCharacterSelectStallRecovery` setting and its configuration control.
- Whenever `CharaSelect` remains visible, a five-minute timer now makes one automatic attempt to load character-list entry 0. The Main Window also exposes a `Load first character now` control that queues the same framework-thread attempt.
- Both triggers require only a visible `CharaSelect` addon, then invoke `_CharaSelectListMenu` callbacks `29, 0` and `21, 0` before accepting the resulting OK confirmation. They never open, navigate, or back out of character select; a fired callback accepts one new login confirmation only.
- The Main Window reports the setting, timer/stall state, and precise blocked reason.

### Changed

- The automatic timer now uses `CharaSelect` visibility as its sole gate, resets when that addon is hidden, and displays `Automatic recovery in m:ss` while armed or `Automatic attempt used` after its one automatic attempt.

### Verification

- Focused Debug x64 character-select recovery coverage passes 5/5, including visible-`CharaSelect` timer arm, `5:00` and `4:32` countdown formatting, one-shot expiry, hidden-addon reset, and re-arm behavior.
- The complete Debug x64 test project passes 502/502. The Debug x64 plugin build succeeds with 0 errors and the existing `PInvoke.User32` NU1601 dependency-resolution warning (reported during restore and build).
- Live-client verification was not performed.
- The focused legacy-null account-persistence regression passes 1/1. The fresh Debug x64 plugin build succeeds with 0 errors and the existing `PInvoke.User32` NU1601 dependency-resolution warning. Live-client verification remains pending.

### Fixed

- Treat a visible `CharaSelect` addon as the complete character-select gate. The generic ECommons addon-ready predicate and `AgentLobby`/entry checks do not apply to this recovery path, which invokes the callback through the visible-addon path.
- Legacy account JSON with null or missing `CharacterCreatedAtUtc` metadata now loads for the existing timestamp backfill without dropping character configurations.
- Every confirmed login now independently registers the ready `Name@World` character against its selected account, including plugin reload while already logged in. An unknown character remains with its selected readable account even when another account file is unreadable; unreadable-only account sets still fail closed. Before-AR automation waits for that registration but keeps its existing task, AutoRetainer, and DAD gates unchanged.

## 2026-08-01 - Fishing handoff waits for Lifestream

### Fixed
- AutoRetainer post-process fishing startup now waits for Lifestream to become idle, retaining the existing post-process hold and before-AR gate until the existing fishing handoff runs.

## 2026-08-01 - Ocean Fishing 1.5-yalm clearance

### Changed
- Ocean Fishing now uses one shared 1.5-yalm clearance policy for continuous rail candidates, the initial start gate, and recovery-point separation from the prior destination.
- The 32-sample cap, stopped-path and facing gates, paired `/ahstart` then `/ac cast` cadence, bounded recovery, and permanent post-acknowledgement movement lock are unchanged. W40 remains a separate active workflow.

### Verification
- Focused Debug x64 fishing policy tests pass 143/143, including the 1.499-yalm rejection and exact 1.5-yalm acceptance boundary. The full Debug x64 suite passes 497/497 tests.
- The Debug x64 plugin build succeeds with zero errors and the existing `PInvoke.User32` NU1601 dependency-resolution warning. No package, deployment, version bump, commit, push, remote-client access, or live-game verification was performed.

## 2026-07-30 - Automatic Register Registrables inventory mode

### Added
- Added the opt-in per-character `RegisterUnregisteredItemsFromInventory` setting, defaulting to `false` for new and existing JSON. Clone and default-to-character copies preserve the value.
- Automatic mode takes one ordered snapshot of readable, loaded `Inventory1` through `Inventory4`, deduplicates item IDs by first bag/slot occurrence, and ignores the personal list for that run. It selects only still-locked direct mounts, minions, fashion accessories, facewear, orchestrion rolls, emotes/hairstyles, bardings, and Triple Triad cards using the ADS action-ID classification. Faded orchestrion materials and unrelated/indirect items are excluded.

### Changed
- Manual mode continues to use only the configured personal list and retains the empty-list blocker. Automatic mode is eligible with an empty personal list.
- The fixed queue skips already registered items, rechecks native registration immediately before use, then waits the existing seven seconds after every use request. A verified unlock advances even if duplicate copies remain; only a still-present locked item retries, with the existing three-attempt limit and warning. Unreadable bag, slot, item-registration, or verification state fails closed, and exhausted items do not trigger a rescan.

### Verification
- Focused Register Registrables, recovery, and automation-catalog tests pass 64/64, including all eight ADS action IDs, faded/unrelated rejection, inventory ordering/deduplication, locked filtering, unreadable-state failure, automatic/manual source selection, empty-list eligibility, exact seven-second verification, duplicate-copy advancement, and three-attempt exhaustion.
- The complete Debug x64 solution suite passes 497/497 tests. The isolated Debug x64 plugin build succeeds with zero errors and only the existing `PInvoke.User32` NU1601 resolution warning.
- No ADS edits, version/manifest/dependency changes, packaging, release, commit, push, client control, or live-game testing was performed. Live acceptance was out of scope and no deferred work was created.

## 2026-07-29 - Jumbo follow-up and shared configuration safety

### Fixed
- Jumbo Cactpot now restores the state-owned Yes click only for the second/third-ticket follow-up prompt. The guarded first-ticket confirmation, purchase system-message verification, payout recovery, ticket cadence, Mini Cactpot, and Saucy behavior are unchanged.
- Per-account saves no longer write a process's entire stale in-memory snapshot over a shared configuration file. Each local process tracks its loaded baseline, locks the account across processes, reads the newest valid disk copy, and merges only locally changed account, default, and character records. Remote character additions/deletions are retained, deliberate local additions/deletions propagate, and a same-character conflict uses the current saver's value.
- Account JSON remains schema-compatible. Saves validate a same-directory temporary file before atomic replacement and retain one last-known-good `.bak`; a malformed primary loads from that backup. If neither copy is valid, loading and saving fail closed without overwriting either file or treating the unreadable account as absent.

### Verification
- Focused Jumbo, persistence, and account-selection tests pass 65/65, including two stale clients editing different characters, remote additions/deletions, intentional bulk changes, same-character conflict precedence, backup recovery, malformed-file refusal, and valid atomic replacement.
- The full Debug suite passes 470/470 tests. The Debug x64 plugin build succeeds with zero errors and only the existing `PInvoke.User32` NU1601 resolution warning.
- No version, manifest, dependency, package, commit, push, deployment, client configuration, or live-game action was performed. Live Jumbo and multi-client verification were not run.

## 2026-07-26 - Retainer Equipping live defect repair

### Fixed
- Saved gearsets are now protected by counted exact fingerprints containing the encoded HQ item ID, glamour, both stains, and all five materia IDs and grades. `Ignore Gearset` preserves the exact saved copies while allowing physical surplus duplicates; `Ignore Armory`, `All Gear`, player-equipped exclusion, compatibility, and allocation behavior are unchanged.
- Retainer equipment-window ownership is now bound to the selected retainer. Multiple upgrades remain in one retainer's window, cross-retainer transitions return to the list exactly once, and the final equipment window closes before completion.
- Native equipment moves now wait 500 ms after opening the window and between items or attempts, dispatch one request at a time, and poll the exact destination for up to two seconds. Nonzero native returns can still settle successfully; unresolved moves retry only while the exact source remains, stop after three total attempts, emit one terminal warning, and continue without discarding earlier upgrades.
- Completion, failure, cancellation, and Full Stop clear all pending move state while retaining the existing bell ownership and collect-only restoration paths.

### Verification
- Focused Retainer Equipment tests pass 29/29, including HQ/customization fingerprints, counted saved copies and surplus duplicates, same-class combat retainers, gatherers, same-retainer batching, final-window closure, asynchronous nonzero-return success, exact verification, bounded retry, source loss, and single terminal-signal behavior.
- The full Debug suite passes 460/460 tests. The Debug x64 plugin build succeeds with zero errors and only the existing `PInvoke.User32` NU1601 resolution warning.
- Packaging, publication, version changes, plugin commits/pushes, DLL copying, client mutation, remote testing, and live-game actions were not performed. Live acceptance remains operator-run.

## 2026-07-25 - Ocean Fishing AutoHook start with direct-cast fallback

### Fixed
- Every eligible Ocean Fishing start now sends exact `/ahstart` first and exact `/ac cast` second in the same tick. AutoHook remains the primary start path, while the direct cast provides a fallback when preset-driven startup does not cast.
- The paired dispatch remains one attempt: one three-second retry cadence, one attempt-counter increment, and one slot toward the existing five-attempt placement-recovery threshold.
- Both commands remain behind the existing continuous-rail placement and Ocean Fishing duty gates. Fishing/Gathering acknowledgement, recovery, voyage-long movement lock, AutoHook preset ownership, and AutoHook lifecycle cleanup are unchanged.

### Verification
- Focused fishing policy tests pass 143/143, including exact command strings, paired-attempt cadence, placement gates, recovery, movement locking, and outside-duty suppression.
- The full Debug suite passes 452/452 tests. The Debug x64 plugin build succeeds with zero errors and only the existing `PInvoke.User32` NU1601 resolution warning.
- Packaging, publication, client configuration, and live-game actions were not performed. Multi-client live acceptance remains pending separately authorized observation.

## 2026-07-25 - Ocean Fishing live Fisher-cap revalidation

### Fixed
- Ocean Fishing now re-reads the current character's Fisher level from native `PlayerState` immediately before acquiring a new run or starting `FishingService`. An unavailable live level fails closed and retries without switching job, traveling, queueing, or casting.
- A non-override candidate whose live Fisher level is at or above the configured cap is rejected even when the cached XADB roster reports a lower level. Current-character rejection stops before run ownership; post-relog rejection releases the owned lifecycle and advances to the next cached candidate.
- The explicit `AlwaysFish` selection now carries override provenance through the startup coordinator, preserving its deliberate cap bypass while normal candidates remain protected.
- Added current-character, unavailable-native-state, post-relog mismatch, next-candidate recovery, and explicit-override regression coverage. W40 voyage positioning and casting behavior is unchanged.

## 2026-07-24 - Ocean Fishing continuous rail placement and settled cast gate

### Fixed
- Replaced the six static boat destinations with continuous Henchman-proven rail sampling. Starboard preserves the middle obstruction gap, port uses its full proven span, and both retain their outward character rotations.
- Each sampling pass rejects candidates within three yalms of another player and rejects recovery points within three yalms of the previous destination. An exhausted 32-candidate pass stops navigation, blocks `/ahstart`, and retries after one second.
- Reaching a destination within 0.5 yalms now stops vnavmesh and applies character rotation. The camera is not rotated. The first `/ahstart` and Fishing/Gathering acknowledgement remain locked until live player clearance is at least three yalms, `vnavmesh.Path.IsRunning` has remained false for one continuous second, and facing readback is within 0.05 radians.
- Clearance loss before acknowledgement resamples as soon as movement is safe; facing verification resamples after ten active seconds, and unavailable path-status IPC fails closed after ten active seconds. Existing navigation stall, timeout, false-`CanFish`, and five-attempt recovery now resample instead of cycling fixed indices.
- The first valid acknowledgement still permanently locks voyage movement. Later route changes and fishing interruptions retry in place without respreading. The existing Ocean Fishing context gate still rejects stale Fishing/Gathering state and `/ahstart` outside the duty.

### Verification
- Focused fishing policy tests pass 143/143, including rail ranges, obstruction-gap preservation, exact three-yalm boundary, bounded sampling, stopped-path resets, facing/path-status timeouts, pre-readiness recovery pauses, movement locking, and outside-duty stale-condition coverage.
- The full Debug suite passes 448/448 tests. The Debug x64 plugin build succeeds with zero errors and only the existing `PInvoke.User32` NU1601 resolution warning.
- Packaging, publication, client configuration, and live-game actions were not performed. Multi-client live acceptance remains pending separately authorized observation.

## 2026-07-24 - Retainer Equipping main-window ordered run

### Added
- Added Retainer Equipping immediately after Refill Listings in the Main Window. The row shows the current character's scheduling checkbox state, cached AutoRetainer readiness or live execution status, a functional Run button, and yellow `WIP` maturity.
- Added exact manual readiness for login, DAD ownership, another engine run, an existing retainer bell session, positive targets, readable/idle AutoRetainer state, selected retainers, target completion, unknown stats, and targeted active ventures. UI probes are cached for five seconds, while a click always forces a fresh AutoRetainer read.
- Added a scoped engine manual-run path that queues only Retainer Equipping, bypasses only its own scheduling checkbox, and suppresses Misc Commands and every unrelated configured task.

### Changed
- Retainer Equipping is now catalogued as `Wip` without changing its `EngineTask` ownership, Before-AR default placement, or normal automatic dispatch.
- Manual execution uses the existing engine state, bell ownership, watchdog, handoff settling, cancellation, cleanup, and collect-only restoration paths. Targeted retainers with active ventures wait for AutoRetainer collection, while already-complete retainers do not block.

### Verification
- Added deterministic WIP-dispatch, isolated-run-scope, scheduling-bypass, hook suppression, readiness matrix, forced-cache-refresh, blocker-reason, and collect-only restoration regressions.
- The complete Debug suite passes 433 tests, and the Debug x64 solution build succeeds with zero errors and only the existing `PInvoke.User32` NU1601 resolution warning.
- Packaging, release, X: copy, and live-game validation were not performed.

## 2026-07-23 - Native gearset confirmation and Ocean Fishing distance gate

### Fixed
- Gear Updater target changes and restoration, Highest Combat Job, and Seasonal Gear restoration now own a three-second confirmation window after every applicable native `EquipGearset` request. Each window polls every framework tick and accepts the first ready `SelectYesno` without reading prompt text or metadata; duplicate gearset requests are suppressed while the window is open, including when the native call returns an error.
- Closing or expiring the gearset confirmation window restarts normal active-gearset verification without consuming another attempt. Current Job Equipment remains unchanged and does not use the confirmation path.
- Ocean Fishing now keeps the initial `/ahstart` and Fishing/Gathering acknowledgement gated until the character is currently within the existing 0.5-yalm fixed-rail threshold. Premature conditions do not increment attempts, stop navigation, mark fishing started, or lock movement.
- Reaching the fixed rail permits the first `/ahstart` immediately without waiting for the 500 ms facing-settlement timer. Arrival no longer stops vnavmesh; the first valid at-destination Fishing/Gathering acknowledgement owns the stop and permanent movement lock.
- Existing fixed-rail stall/timeout cycling, false-`CanFish` fallback, five post-arrival attempts, six coordinates, route behavior, and in-place post-start retries are unchanged.

### Verification
- Added prompt-ready/not-ready, three-second boundary, native-error, duplicate-suppression, final-attempt, and post-window activation-verification regressions across native equipment paths.
- Added pre-arrival cast/acknowledgement suppression, counter/lock preservation, immediate-at-threshold start, acknowledgement ownership, stall recovery, and post-start in-place retry regressions. The full Debug suite contains 420 tests; native/live-game acceptance remains pending.

## 2026-07-23 - P27 six-item recovery and retainer equipping

### Added
- Added a persistent Seal Sweetener II ledger keyed by Free Company ID. Already-active actions leave stock unchanged, confirmed activations decrement exactly once, and successful zero reads remain distinguishable from unreadable FC UI state.
- Added a global ordered fishing-stock catalog and per-character enabled/target settings. Defaults are Versatile Lure at enabled/22 and Plump Worm, Ragworm, and Krill at disabled/99. Catalog removal purges all stored values; later default propagation is explicit.
- Added typed ADS shop purchase start/status/cancel operations. Ocean Fishing requests exact missing quantities in catalog order, verifies final inventory, reports optional partial failures, and blocks only when no Versatile Lure remains.
- Added bounded Fisher fallback after a missing saved gearset or ten unverified equip requests. It reuses an inventory/Armoury Weathered Fishing Rod or asks ADS for exactly one, then uses a verified native inventory move without saving a gearset.
- Added Retainer Equipping for AutoRetainer-enabled retainers. Combat uses AutoRetainer-compatible weighted average item level; gathering uses Perception only. Allocation respects job, level, physical-item uniqueness, both ring slots, source mode, saved-gearset membership, and the independent non-unique filter.
- Added replayable Default & Sync, FC Buff, Fishing, and Retainer Equipping wizards. Apply changes only the current account Default Config and never launches automation.

### Changed
- Retainer source selection now has inventory-only, inventory/Armoury excluding saved gearsets (default), and unrestricted inventory/Armoury modes. Player-equipped containers remain excluded.
- AutoRetainer collect-only state is checkpointed while returned ventures are collected, survives character rotation, and is restored to the original value on success, failure, cancellation, logout, disposal, and recovery.
- The automation catalog now owns 24 per-character enable flags and 18 ordered engine tasks. Retainer Equipping defaults to Before AR. Existing Gysahl Greens and Grade 8 Dark Matter vendor-stock paths are unchanged.
- I68 is resolved as the duplicate umbrella for the I75 FC-action recovery and I72 Fisher fallback work; no additional runtime feature was introduced.

### Verification
- Added deterministic migration, catalog add/remove/sync, FC reconciliation/persistence, ADS partial-outcome, Fisher boundary, source-mode, Perception-only, weighted item-level, strongest-allocation, ring-uniqueness, non-unique, target-zero, retry-signature, and collect-only restoration coverage.
- The full Debug suite passes 412 tests, and the fresh Debug x64 solution build succeeds with zero errors and only the existing `PInvoke.User32` NU1601 resolution warning.
- Native/live-game behavior was not executed and remains pending separately authorized validation.

## 2026-07-22 - Ocean Fishing fixed-rail recovery

### Fixed
- Replaced the live-unverified dynamic vnavmesh edge scan and player/entry-position fallbacks with six proven Henchman/FUTA rail coordinates. Destinations keep canonical starboard/port rotations and are ranked by two-yalm player clearance, greatest clearance, and stable canonical order; player positions are never used as navigation targets.
- Tightened rail arrival to 0.5 yalms. Navigation now stops and applies the canonical facing at arrival, waits 500 ms before a bounded facing reapply, and retries facing at most once per second until Fishing/Gathering acknowledges startup.
- Before the first acknowledgement, Ocean Fishing now advances through and wraps the fixed list on ten seconds without 0.25 yalms of progress, 30 active navigation seconds, ten available/non-busy seconds with `CanFish` false after arrival, or five unacknowledged post-arrival `/ahstart` attempts. Recovery clocks pause during route transitions, unavailable-player states, combat, casting, and occupied states.
- `/ahstart` remains immediately eligible and retries every three seconds while moving or settled. Versatile Lure remains once per seven-minute session, advances preserve session state, and the first Fishing/Gathering acknowledgement still stops navigation immediately and permanently locks movement for the voyage.

### Verification
- Added deterministic fixed-coordinate, canonical-rotation, crowd-ranking, wraparound, stall, timeout, false-`CanFish`, unacknowledged-start, paused-timer, facing-settlement, and permanent-lock regressions while retaining startup, route, lifecycle, result, cleanup, and lure coverage.
- The full Debug suite passes 389/389 tests, and the Debug x64 solution build succeeds with zero errors and only the existing `PInvoke.User32` NU1601 resolution warning.

## 2026-07-22 - P27 holistic automation dispatch and native equipment hardening

### Added
- Added one internal automation catalog that assigns each of the 23 per-character `Enable*` feature flags exactly one stable ID, cadence, maturity, default phase, and runtime owner. The 17 ordered engine tasks now have matching catalog, order, and runtime registrations that fail closed with a visible diagnostic if they diverge.
- Added ordered dispatch for Gear Updater, Highest Combat Job, Current Job Equipment, Seasonal Gear, and Minion Roulette. Existing custom order and phase choices are preserved while the five IDs are inserted deterministically after Register Registrables.
- Added structured runnable, disabled, not-due, blocked, and unsupported planning results. Every AutoRetainer/manual run logs the complete plan, and the configuration/main windows expose registry failures and concrete prerequisite blockers.

### Changed
- Misc Commands is a run-start hook and can now be the only After-AR/manual work. It still does not arm or run a Before-AR pass by itself. Ocean Fishing remains owned by its preemptive startup coordinator and is no longer presented as reorderable.
- Gear Updater, Highest Combat Job, Current Job Equipment, and Seasonal Gear now use bounded native gearset/recommended-equipment/inventory adapters. SimpleTweaks commands, hardcoded job targets, blocking delays, delayed continuations, and temporary framework subscriptions were removed.
- Gear Updater enumerates all 100 saved-gearset slots, chooses one stable gearset per unlocked class/job, verifies native updates, and restores the starting gearset. Highest Combat Job uses saved combat gearsets plus Lumina metadata and actual levels. Current Job Equipment saves only the captured active gearset. Seasonal Gear derives slots from Lumina data, verifies moves and saves, and restores the starting gearset on failure without applying recommended gear.
- Minion Roulette sends exactly one command per run and updates its informational attempt counter without using it as an eligibility gate.

### Fixed
- Empty Register Registrables lists and Rival Wings completion/disable recommendations no longer change character enablement. They now produce visible blocked/skip reasons while preserving their checkboxes.
- Cancellation, character changes, watchdog failures, and Full Stop now clean up the new equipment state machines and recommended-equipment operation state.

### Verification
- Expanded the baseline from 366 to 388 passing tests with catalog/reflection, registry contract, migration, dispatch, misc-hook, native equipment policy, timeout, partial-failure, restoration, and cleanup coverage. The isolated Debug x64 plugin build succeeds with only the existing `PInvoke.User32` NU1601 resolution warning.

## 2026-07-21 - I61/I57 narrow Ocean Fishing positioning and startup fix

### Fixed
- Ocean Fishing now derives its boat position from one read-only voyage-entry vnavmesh scan across 32 directions at 0.5-yalm intervals up to 20 yalms. It chooses the nearest edge at least 2 yalms from other players, otherwise the greatest-clearance edge, faces outward, and uses the specified player/entry fallback when no mesh edge is available.
- Each seven-minute session sets Versatile Lure once and retries `/ahstart` every three seconds, including during initial movement and after fishing is interrupted. Fishing/Gathering acknowledgement stops navigation immediately and permanently locks voyage movement.
- Before fishing has ever started, the first destination may use one scanned alternative only after remaining unfishable for 10 seconds. Route changes, crowd changes, and later failures never trigger repositioning. AutoHook preset ownership and unrelated fishing lifecycle behavior are unchanged.

## 2026-07-20 - I62 recommended-equipment fix

### Fixed
- Equipment updaters now use the native recommended-equipment module instead of `/equiprecommended`, while retaining their existing `/updategearset` save flow and timing.

## 2026-07-17 - P1195 DAD terminal-reservation reacquisition

### Fixed
- A valid DAD v2 `Reserve` received after the retained reservation reached terminal `Released` now initializes a
  fresh `Pending`/`Granting` attempt with new timestamps and a new 15-second lease, including for the same operation
  token. The new attempt can grant normally after VERMAXION and AutoRetainer reach the existing safe boundary.
- Active same-token renewals remain idempotent and extend only the current lease. Conflicting active tokens remain
  rejected without replacing the owner.
- Added regressions for explicit release and lease-expiry reacquisition while retaining renewal and conflict coverage.
  No IPC channel, JSON shape, DTO, enum, configuration, manifest, or plugin version changed.

## v0.0.0.1 - Initial Scaffold

### Added
- Full plugin scaffold with account-based per-character configuration (FrenRider pattern)
- ConfigManager with account/character system, JSON persistence, KrangleService
- ARPostProcessService: Two-phase IPC integration with AutoRetainer
  - Subscribe to OnCharacterAdditionalTask â†’ RequestCharacterPostprocess
  - Subscribe to OnCharacterReadyForPostprocess â†’ run tasks â†’ FinishCharacterPostprocessRequest
- VermaxionEngine: State machine orchestrator that sequences all tasks
- ResetDetectionService: Weekly (Tue 8:00 UTC), daily (15:00 UTC), Saturday detection
- HenchmanService: Stop/start via /henchman off and /henchman on slash commands
- FCBuffService: Seal Sweetener check and purchase flow (stub - needs addon research)
- VerminionService: Lord of Verminion 5x queue (stub - needs ContentsFinder research)
- CactpotService: Mini Cactpot via Saucy, Jumbo Cactpot (stub - needs addon research)
- ChocoboRaceService: legacy external-command racing stub (later replaced by VERMAXION's native observable queue loop)
- MainWindow: Status overview with task table, reset timers, manual run button
- ConfigWindow: Left panel character list, right panel settings (FrenRider-style layout)
- DTR bar entry with status display
- Commands: /vermaxion (main UI), /vmx [on|off|run|cancel|config]

### Known Stubs (Need In-Game Research)
- VerminionService: Duty queue interaction not implemented
- FCBuffService: FreeCompanyAction addon interaction not implemented
- CactpotService: Saucy command syntax needs verification
- CactpotService: Jumbo Cactpot addon interaction not implemented
- ChocoboRaceService: legacy external-command path was still a stub (later superseded by native VERMAXION racing)

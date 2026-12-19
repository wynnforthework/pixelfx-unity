# PixelFX for Unity

**简体中文** · [English](README.en.md)

Unity 程序化像素特效包，包含 **244 个上游移植特效**。在 Effect Library 中预览、调参、保存变体或[创建原创特效](#创建原创特效)，运行时用同一套资产播放。原创脚本和资产保存在游戏项目的 `Assets` 下，升级包时可以继续使用。

样例工程使用 **Unity 2022.3.62f3**，安装、编译和编辑器预览均在此版本验证。

## 特效预览

![重劈的上游与 Unity 画面对照](docs/media/heavy-cleave-unity-comparison.gif)

| Heavy Cleave（重劈） | Fireball Throw（火球投掷） | Thunderclap（雷霆冲击） |
| --- | --- | --- |
| ![重劈斩击与地面冲击](docs/media/heavy-cleave.gif) | ![火球蓄力、飞行与爆炸](docs/media/fireball-throw.gif) | ![电弧从冲击环向外迸发](docs/media/thunderclap.gif) |

<details>
<summary>按类别查看 244 个内置特效动图</summary>

| 类别 | 数量 | 点击名称查看 GIF |
| --- | ---: | --- |
| 奥术 | 12 | [Arcane Beam（奥术光束）](docs/media/arcane-beam.gif) · [Arcane Missiles（奥术飞弹）](docs/media/arcane-missiles.gif) · [Arcane Orb（奥术宝珠）](docs/media/arcane-orb.gif) · [Blink In（闪现入场）](docs/media/blink-in.gif) · [Blink Out（闪现退场）](docs/media/blink-out.gif) · [Magic Circle Cast（魔法阵施法）](docs/media/magic-circle-cast.gif) · [Mana Burst（法力爆发）](docs/media/mana-burst.gif) · [Portal（奥术传送门）](docs/media/portal.gif) · [Rune Circle（符文法阵）](docs/media/rune-circle.gif) · [Spell Charge（法术蓄力）](docs/media/spell-charge.gif) · [Star Fall（群星坠落）](docs/media/star-fall.gif) · [Time Stop（时间停止）](docs/media/time-stop.gif) |
| 生物 | 12 | [Bat（蝙蝠）](docs/media/bat.gif) · [Bird（鸣鸟）](docs/media/bird.gif) · [Butterfly（蝴蝶）](docs/media/butterfly.gif) · [Eyeball（悬浮眼球）](docs/media/eyeball.gif) · [Fish School（鱼群）](docs/media/fish-school.gif) · [Flying Skull（飞行骷髅）](docs/media/flying-skull.gif) · [Frog（青蛙）](docs/media/frog.gif) · [Ghost（幽灵）](docs/media/ghost.gif) · [Jellyfish（水母）](docs/media/jellyfish.gif) · [Slime（史莱姆）](docs/media/slime.gif) · [Snake（蛇）](docs/media/snake.gif) · [Wisp（鬼火）](docs/media/wisp.gif) |
| 爆炸 | 12 | [Barrel Explosion（油桶爆炸）](docs/media/barrel-explosion.gif) · [Big Explosion（大型爆炸）](docs/media/big-explosion.gif) · [Cartoon POW（漫画冲击）](docs/media/cartoon-pow.gif) · [Dirt Explosion（泥土爆炸）](docs/media/dirt-explosion.gif) · [Firework Burst（烟花爆发）](docs/media/firework-burst.gif) · [Firework Rocket（烟花火箭）](docs/media/firework-rocket.gif) · [Grenade（手榴弹）](docs/media/grenade.gif) · [Implosion（内爆）](docs/media/implosion.gif) · [Nuke（核爆）](docs/media/nuke.gif) · [Plasma Explosion（等离子爆炸）](docs/media/plasma-explosion.gif) · [Small Explosion（小型爆炸）](docs/media/small-explosion.gif) · [Smoke Bomb（烟雾弹）](docs/media/smoke-bomb.gif) |
| 火焰 | 12 | [Brazier（火盆）](docs/media/brazier.gif) · [Campfire（篝火）](docs/media/campfire.gif) · [Candle（蜡烛）](docs/media/candle.gif) · [Fire Breath（火焰吐息）](docs/media/fire-breath.gif) · [Fire Ring（火圈）](docs/media/fire-ring.gif) · [Fire Tornado（火焰龙卷）](docs/media/fire-tornado.gif) · [Fireball（火球）](docs/media/fireball.gif) · [Flame Pillar（火焰柱）](docs/media/flame-pillar.gif) · [Flamethrower（喷火器）](docs/media/flamethrower.gif) · [Meteor（陨石）](docs/media/meteor.gif) · [Spirit Flame（幽灵火焰）](docs/media/spirit-flame.gif) · [Torch（壁挂火把）](docs/media/torch.gif) |
| 神圣 | 10 | [Blessing（祝福）](docs/media/blessing.gif) · [Divine Shield（神圣护盾）](docs/media/divine-shield.gif) · [Feather Burst（羽毛爆散）](docs/media/feather-burst.gif) · [Halo（光环）](docs/media/halo.gif) · [Heal（治疗）](docs/media/heal.gif) · [Healing Ring（范围治疗）](docs/media/healing-ring.gif) · [Holy Pillar（圣光柱）](docs/media/holy-pillar.gif) · [Resurrection（复活）](docs/media/resurrection.gif) · [Smite（圣击）](docs/media/smite.gif) · [Sunburst（日芒）](docs/media/sunburst.gif) |
| 冰霜 | 10 | [Blizzard Vortex（暴雪漩涡）](docs/media/blizzard-vortex.gif) · [Freeze（冰冻）](docs/media/freeze.gif) · [Frost Breath（冰霜吐息）](docs/media/frost-breath.gif) · [Frost Nova（冰霜新星）](docs/media/frost-nova.gif) · [Ice Crystal（冰晶）](docs/media/ice-crystal.gif) · [Ice Lance（冰枪）](docs/media/ice-lance.gif) · [Ice Shatter（冰块碎裂）](docs/media/ice-shatter.gif) · [Ice Spikes（冰刺）](docs/media/ice-spikes.gif) · [Icicle Fall（冰锥坠落）](docs/media/icicle-fall.gif) · [Snowflake Burst（雪花爆发）](docs/media/snowflake-burst.gif) |
| 命中 | 11 | [Blunt Hit（钝击）](docs/media/blunt-hit.gif) · [Bullet Impact（子弹撞击）](docs/media/bullet-impact.gif) · [Critical Hit（暴击）](docs/media/crit-hit.gif) · [Ground Slam（震地）](docs/media/ground-slam.gif) · [Heavy Landing（重落地）](docs/media/heavy-landing.gif) · [Hit Flash（受击闪白）](docs/media/hit-flash.gif) · [Hit Spark（命中火花）](docs/media/hit-spark.gif) · [Impact Frame（打击闪帧）](docs/media/impact-frame.gif) · [Parry（招架）](docs/media/parry.gif) · [Ricochet（跳弹）](docs/media/ricochet.gif) · [Shield Block（护盾格挡）](docs/media/shield-block.gif) |
| 闪电 | 11 | [Ball Lightning（球状闪电）](docs/media/ball-lightning.gif) · [Chain Lightning（连锁闪电）](docs/media/chain-lightning.gif) · [Charge Up（闪电蓄力）](docs/media/charge-up.gif) · [Electrified（触电状态）](docs/media/electrified.gif) · [Lightning Strike（落雷）](docs/media/lightning-strike.gif) · [Plasma Ball（等离子球）](docs/media/plasma-ball.gif) · [Spark Arc（爬升电弧）](docs/media/spark-arc.gif) · [Storm Cloud（雷暴云）](docs/media/storm-cloud.gif) · [Tesla Coil（特斯拉线圈）](docs/media/tesla-coil.gif) · [Thunderclap（雷霆冲击）](docs/media/thunderclap.gif) · [Zap Hit（电击命中）](docs/media/zap-hit.gif) |
| 近战 | 12 | [Claw Swipe（利爪挥击）](docs/media/claw-swipe.gif) · [Dagger Flurry（匕首连斩）](docs/media/dagger-flurry.gif) · [Double Slash（交叉双斩）](docs/media/double-slash.gif) · [Hammer Smash（重锤猛击）](docs/media/hammer-smash.gif) · [Heavy Cleave（重劈）](docs/media/heavy-cleave.gif) · [Scythe Reap（镰刀横扫）](docs/media/scythe-reap.gif) · [Spear Sweep（长枪横扫）](docs/media/spear-sweep.gif) · [Spin Slash（旋风斩）](docs/media/spin-slash.gif) · [Sword Slash（剑斩）](docs/media/sword-slash.gif) · [Thrust（突刺）](docs/media/thrust.gif) · [Uppercut（上勾拳）](docs/media/uppercut.gif) · [Whip Crack（鞭击）](docs/media/whip-crack.gif) |
| 组合动作 | 12 | [Arrow Shot（射箭）](docs/media/arrow-shot.gif) · [Dash Strike（冲刺斩）](docs/media/dash-strike.gif) · [Earth Stomp（大地践踏）](docs/media/earth-stomp.gif) · [Fireball Throw（火球投掷）](docs/media/fireball-throw.gif) · [Ground Pound（腾空砸地）](docs/media/ground-pound.gif) · [Holy Smite（神圣惩击）](docs/media/holy-smite.gif) · [Ice Lance Throw（冰枪投掷）](docs/media/ice-lance-throw.gif) · [Lightning Call（召雷）](docs/media/lightning-call.gif) · [Meteor Call（陨石召唤）](docs/media/meteor-call.gif) · [Pistol Shots（手枪三连射）](docs/media/pistol-shots.gif) · [Rocket Launcher（火箭筒）](docs/media/rocket-launcher.gif) · [Sword Combo（剑术三连击）](docs/media/sword-combo.gif) |
| 自然 | 13 | [Acid Splash（酸液飞溅）](docs/media/acid-splash.gif) · [Boulder（巨石）](docs/media/boulder.gif) · [Earth Spike（地刺）](docs/media/earth-spike.gif) · [Healing Bloom（治愈之花）](docs/media/healing-bloom.gif) · [Leaf Storm（落叶风暴）](docs/media/leaf-storm.gif) · [Poison Cloud（毒雾）](docs/media/poison-cloud.gif) · [Quake（地震）](docs/media/quake.gif) · [Root Snare（树根缠绕）](docs/media/root-snare.gif) · [Spore Burst（孢子爆发）](docs/media/spore-burst.gif) · [Thorns（荆棘突刺）](docs/media/thorns.gif) · [Tornado（龙卷风）](docs/media/tornado.gif) · [Toxic Puddle（剧毒泥潭）](docs/media/toxic-puddle.gif) · [Vine Whip（藤鞭）](docs/media/vine-whip.gif) |
| 拾取 | 11 | [Chest Open（宝箱开启）](docs/media/chest-open.gif) · [Coin Spin（旋转金币）](docs/media/coin-spin.gif) · [Collect Burst（拾取迸光）](docs/media/collect-burst.gif) · [Crystal Shard（水晶碎片）](docs/media/crystal-shard.gif) · [Gem Spin（旋转宝石）](docs/media/gem-spin.gif) · [Heart Pickup（爱心拾取）](docs/media/heart-pickup.gif) · [Key Glint（银钥闪光）](docs/media/key-glint.gif) · [Loot Beam（战利品光柱）](docs/media/loot-beam.gif) · [Potion（魔法药水）](docs/media/potion.gif) · [Power Star（能量星）](docs/media/power-star.gif) · [XP Orb（经验球）](docs/media/xp-orb.gif) |
| 投射物 | 13 | [Arrow（箭矢）](docs/media/arrow.gif) · [Bullet Tracer（曳光弹）](docs/media/bullet-tracer.gif) · [Cannon Shot（火炮发射）](docs/media/cannonball.gif) · [Energy Disc（能量飞盘）](docs/media/energy-disc.gif) · [Homing Missile（追踪导弹）](docs/media/homing-missile.gif) · [Laser Bolt（激光弹）](docs/media/laser-bolt.gif) · [Magic Missile（魔法飞弹）](docs/media/magic-missile.gif) · [Pistol Shot（手枪单发）](docs/media/muzzle-pistol.gif) · [Plasma Shot（等离子弹）](docs/media/plasma-shot.gif) · [Rocket（火箭）](docs/media/rocket.gif) · [Shotgun Blast（霰弹枪射击）](docs/media/muzzle-shotgun.gif) · [Signal Flare（信号弹）](docs/media/flare.gif) · [SMG Burst（冲锋枪连射）](docs/media/muzzle-smg.gif) |
| 科幻 | 12 | [EMP Blast（电磁脉冲爆发）](docs/media/emp-blast.gif) · [Energy Core（能量核心）](docs/media/energy-core.gif) · [Force Field（力场护盾）](docs/media/force-field.gif) · [Glitch（信号故障）](docs/media/glitch.gif) · [Hologram（全息投影）](docs/media/hologram.gif) · [Jetpack（喷气背包）](docs/media/jetpack.gif) · [Laser Grid（激光栅栏）](docs/media/laser-grid.gif) · [Scanner（扫描仪）](docs/media/scanner.gif) · [Teleporter Pad（传送平台）](docs/media/teleporter-pad.gif) · [Tractor Beam（牵引光束）](docs/media/tractor-beam.gif) · [Warp In（传送降临）](docs/media/warp-in.gif) · [Warp Out（传送离场）](docs/media/warp-out.gif) |
| 暗影 | 12 | [Black Hole（黑洞）](docs/media/black-hole.gif) · [Curse（诅咒）](docs/media/curse.gif) · [Dark Explosion（暗影爆炸）](docs/media/dark-explosion.gif) · [Eclipse（日食）](docs/media/eclipse.gif) · [Grasping Hands（暗影之手）](docs/media/grasping-hands.gif) · [Hex Sigil（诅咒法印）](docs/media/hex-sigil.gif) · [Life Steal（生命汲取）](docs/media/life-steal.gif) · [Necro Skulls（亡灵骷髅）](docs/media/necro-skulls.gif) · [Shadow Flames（暗影火焰）](docs/media/shadow-flames.gif) · [Shadow Tendrils（暗影触须）](docs/media/shadow-tendrils.gif) · [Soul Drain（灵魂汲取）](docs/media/soul-drain.gif) · [Void Orb（虚空法球）](docs/media/void-orb.gif) |
| 生成与消散 | 10 | [Coin Drop（金币掉落）](docs/media/coin-drop.gif) · [Disintegrate（角色瓦解）](docs/media/disintegrate.gif) · [Dissolve Burn（燃烧消散）](docs/media/dissolve-burn.gif) · [Egg Hatch（破壳孵化）](docs/media/egg-hatch.gif) · [Poof（烟雾消失）](docs/media/poof.gif) · [Respawn Beam（重生光柱）](docs/media/respawn-beam.gif) · [Shatter Death（冰碎死亡）](docs/media/shatter-death.gif) · [Soul Rise（灵魂升起）](docs/media/soul-rise.gif) · [Spawn Portal（召唤传送门）](docs/media/spawn-portal.gif) · [Summon Rise（召唤升起）](docs/media/summon-rise.gif) |
| 状态 | 13 | [Bleeding（流血）](docs/media/bleeding.gif) · [Burning（燃烧）](docs/media/burning.gif) · [Charmed（魅惑）](docs/media/charmed.gif) · [Confused（混乱）](docs/media/confused.gif) · [Cursed（诅咒）](docs/media/cursed.gif) · [Frozen（冰冻）](docs/media/frozen.gif) · [Haste（加速）](docs/media/haste.gif) · [Petrified（石化）](docs/media/petrified.gif) · [Poisoned（中毒）](docs/media/poisoned.gif) · [Rage（狂怒）](docs/media/rage.gif) · [Sleep（睡眠）](docs/media/sleep.gif) · [Slowed（减速）](docs/media/slowed.gif) · [Stunned（眩晕）](docs/media/stunned.gif) |
| 转场 | 10 | [Blinds（百叶窗）](docs/media/blinds.gif) · [Burn Away（燃尽转场）](docs/media/burn-away.gif) · [CRT Off（显像管关机）](docs/media/crt-off.gif) · [Diamond Wipe（菱晶转场）](docs/media/diamond-wipe.gif) · [Glitch Wipe（故障转场）](docs/media/glitch-wipe.gif) · [Iris（圆形光圈）](docs/media/iris.gif) · [Pixel Dissolve（像素溶解）](docs/media/pixel-dissolve.gif) · [Shatter Wipe（玻璃碎裂转场）](docs/media/shatter-wipe.gif) · [Slash Wipe（斩切转场）](docs/media/slash-wipe.gif) · [Star Iris（星形光圈）](docs/media/star-iris.gif) |
| 界面 | 12 | [Achievement（成就解锁）](docs/media/achievement.gif) · [Coin Collect（金币收集）](docs/media/coin-collect.gif) · [Combo Counter（连击计数）](docs/media/combo-counter.gif) · [Confetti（礼花彩纸）](docs/media/confetti.gif) · [Countdown（起跑倒计时）](docs/media/countdown.gif) · [Crit Number（暴击数字）](docs/media/crit-number.gif) · [Damage Number（伤害数字）](docs/media/damage-number.gif) · [Exclamation（惊叹号）](docs/media/exclamation.gif) · [Health Bar Hit（血条受击）](docs/media/health-bar-hit.gif) · [Heart Lost（心形碎裂）](docs/media/heart-lost.gif) · [Level Up（升级）](docs/media/level-up.gif) · [Quest Complete（任务完成）](docs/media/quest-complete.gif) |
| 水 | 12 | [Bubbles（水下气泡）](docs/media/bubbles.gif) · [Drip（岩尖滴水）](docs/media/drip.gif) · [Fountain（石池喷泉）](docs/media/fountain.gif) · [Geyser（间歇泉）](docs/media/geyser.gif) · [Rain Splash（雨滴溅水）](docs/media/rain-splash.gif) · [Ripples（涟漪）](docs/media/ripples.gif) · [Splash（落水飞溅）](docs/media/splash.gif) · [Water Jet（高压水流）](docs/media/water-jet.gif) · [Water Orb（悬浮水球）](docs/media/water-orb.gif) · [Waterfall（瀑布）](docs/media/waterfall.gif) · [Wave Crash（浪花拍岸）](docs/media/wave-crash.gif) · [Whirlpool（漩涡）](docs/media/whirlpool.gif) |
| 天气 | 12 | [Aurora（极光）](docs/media/aurora.gif) · [Blizzard（暴风雪）](docs/media/blizzard.gif) · [Cherry Blossoms（樱花飘落）](docs/media/cherry-blossoms.gif) · [Clouds（月夜云层）](docs/media/clouds.gif) · [Falling Leaves（秋叶飘落）](docs/media/falling-leaves.gif) · [Fireflies（萤火虫）](docs/media/fireflies.gif) · [Fog（月夜薄雾）](docs/media/fog.gif) · [God Rays（斜射光束）](docs/media/god-rays.gif) · [Rain（斜雨）](docs/media/rain.gif) · [Shooting Stars（流星雨）](docs/media/shooting-stars.gif) · [Snow（飘雪）](docs/media/snow.gif) · [Storm（雷暴）](docs/media/storm.gif) |

</details>

## 安装与运行样例

在 Unity 中打开 **Window > Package Manager > + > Add package from git URL**，粘贴完整库的安装地址。

```text
https://github.com/wynnforthework/pixelfx-unity.git?path=/Packages/com.pixelfx.unity#v1.0.0
```

- **离线安装**　从 [GitHub Releases](https://github.com/wynnforthework/pixelfx-unity/releases) 下载版本附件中的 `.tgz`，在 Package Manager 选择 **Add package from tarball**。从本地源码安装时，选择 **Add package from disk** 并指定 `Packages/com.pixelfx.unity/package.json`。
- **升级**　Git 安装的项目可在 `Packages/manifest.json` 中把 `com.pixelfx.unity` 地址末尾的版本标签换成目标版本。需要复现早期小型库时用 `#v0.1.0`。旧项目用过手里剑的，请先阅读[迁移说明](docs/authoring.md#upgrading-a-project-that-used-shuriken)，备份脚本、资产与对应的 `.meta`。旧 Demo 如果仍在使用 `PixelFxLibrary.Shuriken`，升级前请备份并移除旧按钮或替换为当前样例脚本，以免编译报错。
- **运行样例**　在包的 **Samples** 页导入 **PixelFX Demo**，或用 Unity 打开仓库根目录。选择 **Tools > PixelFX > Open Demo**，如果菜单提示导入或 **Update Demo Script**，完成编译后再次打开，进入 Play Mode 切换特效。**Open Heavy Cleave Demo** 可单独演示重劈。

向 `main` 推送 `Packages/com.pixelfx.unity/` 的变更时，GitHub Actions 每次推送发布一个版本，默认递增补丁号。只改文档或项目 `Assets` 时跳过发布。已固定版本的项目可自行选择升级时间。

## 创建原创特效

调整已有特效的颜色、播放速度或摆放时，直接用 **Save As Variant**。需要自己定义形状、运动和粒子时，从基础模板开始。

1. 打开 **Tools > PixelFX > Effect Library**，点击 **+ New Effect**。例如名称填 `Storm Pulse`，ID 用 `original/storm-pulse`，选择类别，设置画布、锚点和时长。
2. Unity 编译后，在 **Originals** 中预览模板的光点与扩散粒子。脚本 `StormPulseEffect.cs` 和默认资产 `storm-pulse.asset` 位于 `Assets/PixelFX/Originals/StormPulse/`。首次安装时 **Originals** 为空。
3. 选中原创并点 **Copy for AI**，将复制的内容和下方这类需求一起粘贴到 Codex。也可以直接编辑生成的 C# 脚本。

   > 只修改这个原创目录中的 C#。让光点先收缩 0.2 秒，再炸开成一圈蓝色电弧。开放半径和粒子数量两个参数，简化档保留电弧。固定种子时，来回拖动时间轴应看到相同画面。

4. 回到 Unity 等待编译，在时间轴上检查起始、爆发与结束画面。要保留多种调参结果，可以将变体保存到 `Assets/PixelFX/Variants/`。

本仓库默认忽略原创目录。请在自己的游戏项目中备份或提交原创、变体和对应的 `.meta`，跨项目复用时一起复制。发布包仅包含官方特效。[原创制作规范](docs/authoring.md#project-originals)

## 预览与保存变体

![Unity Effect Library 的特效网格、播放时间轴和参数面板](docs/media/effect-library.png)

打开 **Tools > PixelFX > Effect Library**。搜索框右侧的下拉框提供 **All**（全部）、**Built-in**（上游移植本体）、**Variants**（已保存的变体）和 **Originals**（原创特效）。在当前分类中可按特效名称、ID、类别或变体名称搜索。选中特效后，可在编辑模式下播放、暂停、逐帧查看或拖动时间轴。参数修改会即时应用到预览草稿。点击 **Save As Variant** 会在 `Assets` 下创建变体资产，并切到 **Variants** 筛选项选中新资产。点击 **Update Variant** 可将草稿写回当前选中的用户变体，并支持撤销。目标距离、次要目标和质量档可用于预览不同场景。

<details>
<summary>展开查看各特效的参数、分层和演示说明</summary>

选中 **Cartoon POW** 后，可在 **Text** 中将 `POW!` 改为 `BAM!` 等短词，也可清空文字只显示星爆。上游点阵字体支持英文字母、数字和部分标点，其他字符按空格处理。文字可随变体保存。

在 **Nuke（核爆）** 的调色板中，前八格控制火焰，第九格控制烟尘。Demo 中的 **Nuke** 按钮会在角色脚下播放，爆心固定在释放时的位置。

在 **Frost Nova（冰霜新星）** 中，用 **Reach (px)** 调整冰环和三圈冰晶的扩散范围（48–120 像素，默认 104）。保存变体后，冰环仍在 0.42 秒释放，总时长仍为 3.4 秒。

**Ice Spikes（冰刺）** 沿播放方向从脚下依次升起，在 1.36 秒一起闪白，1.42 秒碎裂。用 **Reach (px)** 调整传播距离（60–180，默认 172），用 **Height (px)** 调整冰刺高度（16–66，默认 56）。两个参数都可随变体保存。

**Ice Shatter（冰块碎裂）** 从左侧受击，裂纹分两次扩散，冰块在 0.68 秒碎裂。在 **Middle** 分层下，冰块和碎片遮挡角色，地霜和冰尘位于角色身后。

**Ice Crystal（冰晶）** 每 3 秒上下浮动一次并转过 60°。用 **Hover Height (px)** 设置悬浮高度（24–48，默认 34），可随变体保存。**Middle** 将地面阴影、光池和远处冰尘放在角色身后，晶体和近处冰尘显示在角色前方。

**Snowflake Burst（雪花爆发）** 在脚底锚点上方 48 像素处聚霜，0.16 秒时闪白并向外散出旋转的六角雪花。**Snowflakes** 可设置 1–18 片雪花，默认 9 片，随变体保存。Demo 用 **Upper** 在角色前方播放，位置固定在施放时的脚底。

**Icicle Fall（冰锥坠落）** 从滴水、颤动到断裂下落，约 0.94 秒时撞地碎裂。Demo 使用施放时的脚底快照。**Middle** 将阴影、地霜和冲击环远端放在角色身后，冰锥、碎片和冲击环近端显示在角色前方。

**Ice Lance（冰枪）** 以枪尖为锚点，枪身光脉冲、冷气环和冰霜拖尾每 0.8 秒循环一次。用 **Lance Length (px)** 调整枪身长度（24–46，默认 40），可随变体保存。单次播放持续一个周期。游戏控制弹体移动，设置 `Direction` 指定朝向，用 `Upper` 绑定枪尖锚点即可跟随弹体并显示在角色前方。

**Frost Breath（冰霜吐息）** 从口部沿指定方向喷出，每个周期 1.2 秒。**Middle** 将风锥和大团冷雾放在角色身后，口部亮光、近处雾团、雪粒和冰晶显示在角色前方。用 **Spread (rad)** 调整扩散半角（0.08–0.24，默认 0.21），用 **Puff Speed** 调整雾团速度倍率（0.6–1.15，默认 1）。两项都可随变体保存，简化档省略雾团和装饰粒子。

**Blizzard Vortex（暴雪漩涡）** 以脚底为锚点，每 2 秒循环一次。**Middle** 让风带与冰晶绕过角色时在前后两层间切换。用 **Vortex Height (px)** 调整高度（48–80，默认 80），可随变体保存。简化档保留风带、漏斗、积雪和冷光，省去散雪、冰晶和雪雾。

**Bullet Impact（子弹撞击）** 以墙脚为锚点，默认从左向右击中墙面。用 **Impact Height (px)** 调节命中高度（16–36，默认 24），用 **Stone Color** 调节碎石、烟尘和弹痕的颜色。两项都可保存到变体。**Middle** 将烟尘放在参考物后方，火花、碎石和逐渐冷却的弹痕画在前方。简化档保留闪光、半环和弹痕，三档均在 1.4 秒结束。

**Ricochet（跳弹）** 以地面接触点为锚点，曳光弹在 0.05 秒时触地并反弹，擦痕从远端逐渐冷却。使用 **Middle** 可让擦痕和扬尘位于角色身后，弹道、闪光和火花显示在身前。用 **Stone Color** 调整碎石和扬尘颜色并保存变体。简化档保留弹道、闪光、半环和擦痕，三档都在 1.1 秒结束。

**Shield Block（护盾格挡）** 以角色脚底为锚点。使用 **Middle** 时，角色会挡住远侧网格，近侧盾面、命中闪光和两道涟漪显示在身前。盾面从 0.5 秒起逐格消散。用 **Spark Palette** 单独调整火花配色并保存变体。简化档省去火花和漂浮光点，三档都在 1.1 秒结束。Demo 为适配较高的角色将护盾放大到 1.65 倍，本体保留上游比例。

**Ball Lightning（球状闪电）** 以地面为锚点，电球沿闭合轨迹漂移，在第 62–65 帧向地面放电。绑定角色时，选择 **Upper** 让电球和落地闪光显示在身前。用 **Spark Palette** 单独调整飞溅火花的颜色。简化档保留球体、拖尾、电弧和放电，省去漂浮光点与飞溅火花。默认速度下，运行时每次播放一个 4 秒周期，可在 Effect Library 中循环预览。

**Chain Lightning（连锁闪电）** 从施法者手边依次跳向三个固定落点。绑定角色时，选择 **Middle** 让烟雾和地面焦痕位于身后，电弧与命中闪光显示在身前。整条闪电可以跟随施法者，也可以停在施放时的位置。用 **Spark Palette** 调整电火花颜色。简化档保留电弧、闪光和焦痕，省去装饰粒子。默认速度下三档均在 1.8 秒结束。

**Charge Up（闪电蓄力）** 在施法者手边聚集电弧，释放时向外迸发八道闪电和两圈冲击波。用 **Charge Duration** 调节蓄力时间（0.1–4 秒，默认 1.6 秒），用 **Spark Palette** 调整火花颜色。默认速度下释放阶段持续 1.1 秒。选择 **Middle** 让地面光晕和烟雾位于角色身后。绑定可读的 Simple SpriteRenderer 后，靠近电球的角色边缘会亮起，释放时角色短暂闪白。没有可用遮罩时仍可播放电球、电弧和冲击波。

**Electrified（触电状态）** 每个周期持续 2 秒，在第 3、22、41 帧触发三次闪光。用 **Middle** 绑定贴图可读的 Simple SpriteRenderer，角色身后会出现描边和脚底光晕，身前的电弧沿轮廓跳动，闪光保留原图明暗。简化档省去飞溅火花。Effect Library 未选择角色时会使用预览小人。运行时缺少可用遮罩时，保留光晕和接地电弧。

**Lightning Strike（落雷）** 以地面为锚点，法阵蓄力后在 0.76、1.04 和 1.26 秒连续落雷。选择 **Middle** 时，法阵远侧和地面裂纹在角色身后，近侧法阵、闪电和命中闪光在身前。用 **Spark Palette** 单独调整电火花。简化档保留三次雷击、接地电弧和逐渐冷却的焦痕，省去装饰粒子。默认速度下三档均在 3 秒结束。Demo 将特效缩至 0.72 倍以展示完整雷柱。

**Plasma Ball（等离子球）** 的电丝从球芯伸向玻璃，在接触点分叉。用 **Tendrils** 调整电丝数量（默认 9 条，范围 1～24 条），可将配色和数量保存为变体。底座对齐地面，整盏灯保持直立。简化档保留球芯脉动和接触点闪光，省去细小分叉和沿电丝的光晕。默认速度下，勾选 **Loop** 可连续预览，运行时每次播放一个 3 秒周期。

**Spark Arc（爬升电弧）** 从两根电极底部起弧，沿电极向上拉长，在 1.42 秒时断开。电极逐渐冷却，底部再次闪烁。用 **Palette** 调整电弧颜色，用 **Spark Palette** 单独调整火星和熔滴。简化档保留电弧、断裂闪光和电极余热，省去烟雾、火星和熔滴。默认速度下每次播放 2 秒，勾选 **Loop** 可连续预览。

**Storm Cloud（雷暴云）** 以地面为锚点，云内闪光照亮斜雨，约 1.73 秒时落下一道闪电。用 **Cloud Palette** 和 **Rain Palette** 分别调整云层和雨水，用 **Palette** 调整闪电，用 **Spark Palette** 调整落点火星。四套配色都能保存为变体。简化档保留三分之一的雨线、云内闪光和落雷，省去水花、云底碎雾和火星。默认速度下每次播放 3 秒，勾选 **Loop** 可连续预览。

**Tesla Coil（特斯拉线圈）** 的电弧从钢环前后分批放出，约 0.47 秒时击中右侧地面，约 1.57 秒时击中左侧。用 **Copper Palette** 和 **Steel Palette** 调整铜线与钢环，用 **Palette** 和 **Spark Palette** 调整电弧与火星。四套配色都能保存为变体。简化档保留主电弧、接地闪光和焦痕，省去电晕、短小放电、烟雾和火星。默认速度下每次播放 2.4 秒，勾选 **Loop** 可连续预览。

**Thunderclap（雷霆冲击）** 在 0.12 秒时闪白，八道闪电从施法者身边迸发。选择 **Middle** 时，远侧冲击环、焦痕和烟尘在角色身后，近侧环与闪电在身前。绑定可读取的 Simple SpriteRenderer 可让闪白贴合角色轮廓。缺少遮罩时仍会播放闪电和冲击环。用 **Reach (px)** 调整地面环半径（32～120 像素，默认 104），用 **Spark Palette** 调整电火花。简化档省去粒子。默认速度下播放 1.9 秒，角色动作、顿帧和震屏由游戏控制。

**Claw Swipe（利爪挥击）** 在攻击者前方每隔 0.04 秒划出一道爪痕，共三道。爪痕从两端收拢，留下逐渐淡出的红色点痕。绑定角色时以脚底为锚点，Demo 用 `Upper` 将爪痕画在角色前方。用 `Direction` 旋转挥击方向，用 `Palette` 和 `Spark Palette` 分别调整爪痕和火花颜色。简化档保留爪痕和闪光，省去火花、飞屑和液滴。

**Dagger Flurry（匕首连斩）** 每隔 0.055 秒换一个角度挥刀，连出六刀后在第 0.37 秒横斩收尾。绑定角色时以脚底为锚点，Demo 用 `Upper` 将刀光画在角色前方。用 `Direction` 旋转整套连斩，`Palette` 调刀光，`Spark Palette` 调火花。简化档保留刀光、闪光和点状残影，省去火花、弧形碎片和星点。

**Double Slash（交叉双斩）** 先向下劈，0.14 秒时反向上挑。两道刀光在 0.152 秒交汇并闪白，留下逐渐淡出的 X 形点状残影。Demo 以攻击者脚底为锚点，用 `Upper` 将刀光画在角色前方。用 `Direction` 旋转双斩，用 `Palette` 和 `Spark Palette` 分别调整刀光和火花。简化档保留两刀、交点闪光和残影，省去装饰粒子。

**Hammer Smash（重锤猛击）** 在 0.15 秒时砸向地面。Demo 以攻击者脚底为锚点，使用 `Middle` 让角色挡住远侧半环和烟尘，近侧半环、锤影、光罩与飞石画在角色前方。用 `Direction` 旋转攻击方向，`Stone Color` 调整地面、碎石和烟尘的颜色。简化档保留挥锤、冲击环、闪光、光罩和地面裂纹。[查看角色分层对照](docs/media/hammer-smash-layers.png)

**Scythe Reap（镰刀横扫）** 在 0.08 秒起挥，0.42 秒扫至左侧，短暂停留后从尾端逐渐散成雾气和细丝。Demo 以攻击者脚底为锚点，使用 `Middle` 将暗色远刃和雾气放在角色身后，亮色近刃和刀尖闪光画在角色前方。细丝按脱离刀刃时的位置分层。简化档保留刀光、闪光和撕裂消散。[查看角色分层对照](docs/media/scythe-reap-layers.png)

**Spear Sweep（长枪横扫）** 在 0.13 秒内从腿后扫向身前，枪尖闪过后，烟尘沿地面继续翻滚。Demo 以攻击者脚底为锚点，用 `Middle` 将远侧枪刃和烟尘放在角色身后，近侧枪刃、砂砾和火花画在身前。`Palette`、`Spark Palette` 和 `Stone Color` 分别控制枪刃、火花和地面尘土的颜色。简化档保留枪刃、闪光和点状残影。[查看角色分层对照](docs/media/spear-sweep-layers.png)

**Spin Slash（旋风斩）** 的刀光在 0.17 秒内绕角色一周，内圈残影稍晚跟上。闭合时整圈闪白，向外扩散后化为光点。Demo 以攻击者脚底为锚点，使用 `Middle` 让远侧刀光从身后掠过，近侧刀光遮住角色。`Radius (px)` 可在 24–64 像素间调整，默认 46。`Palette` 和 `Spark Palette` 分别控制刀光和火星。简化档保留双层刀光、闪光和点状轨迹，省去装饰粒子。[查看角色分层对照](docs/media/spin-slash-layers.png)

**Sword Slash（剑斩）** 在 0.06 秒内向前挥出一道弧形剑光，内侧残影晚 0.017 秒跟上。剑尖闪光后，剑光从白色渐变到深蓝，留下点状轨迹。Demo 以攻击者脚底为锚点，使用 `Upper` 将剑光画在身前。`Radius (px)` 可调范围为 24–52 像素，默认 42。`Palette` 和 `Spark Palette` 分别控制剑光和火星。简化档保留双弧、闪光和轨迹，省去装饰粒子。[查看原版与角色预览对照](docs/media/sword-slash-comparison.png)

**Thrust（突刺）** 从手边射出七道光束，0.07 秒时刺点亮起四角星，穿刺光环随即向前扩散。Demo 以攻击者脚底为锚点，使用 `Upper` 将突刺画在身前。`Reach (px)` 控制从手边到刺点的距离，默认 66 像素，可调范围为 32–96 像素。`Palette` 和 `Spark Palette` 分别控制光束和火星。简化档保留光束、闪光和穿刺光环，省去速度线与粒子。[查看原版与角色预览对照](docs/media/thrust-comparison.png)

**Uppercut（上勾拳）** 从脚边挥出一道上升的弧光，0.076 秒时在弧光顶端爆开一颗带描边的星，随后光环向外扩散，星形旋转收缩。Demo 以攻击者脚底为锚点，使用 `Upper` 将特效画在身前。用 `Outline Color` 调整星形描边，`Palette` 和 `Spark Palette` 分别控制主色和火星。简化档保留弧光、星形、光环和闪光，省去速度线、放射线与粒子。[查看原版与角色预览对照](docs/media/uppercut-comparison.png)

**Whip Crack（鞭击）** 的鞭圈沿鞭身加速展开，0.21 秒时鞭梢甩出白色闪光和扩散的气环，随后鞭身下垂回收。Demo 以攻击者脚底为锚点，用 `Upper` 将鞭击画在身前。`Whip Length (px)` 可调范围为 40–96 像素，默认 76。`Palette` 和 `Spark Palette` 分别控制鞭身和火星。简化档保留鞭身、鞭梢轨迹、闪光和气环，省去残影、碎光和粒子。[查看原版与角色预览对照](docs/media/whip-crack-comparison.png)

**Arrow（箭矢）** 以箭尖为锚点，`Direction` 决定朝向。游戏可以用 `Upper` 绑定移动中的箭尖，让整支箭显示在角色前方。运行时默认播放一个 0.6 秒周期，在 Effect Library 勾选 **Loop** 可连续预览。Arrow 和 Arrow Shot 共用箭羽、木杆、金属箭头和气流配色。简化档保留箭羽摆动和箭头反光，省去风线和涡流。Demo 的 **Arrow** 按钮演示箭尖跟随。[动图](docs/media/arrow.gif) · [逐帧对照](docs/media/arrow-comparison.png)

**Bullet Tracer（曳光弹）** 从白热弹头向后拖出金红色光迹。用 **Trail Length (px)** 调整拖尾长度，默认 120 像素。完整档下可用 **Smoke Palette** 调整烟雾配色，用 **Spark Speed** 调整火星向后散开的速度。简化档保留弹头、亮芯和逐渐冷却的光迹。运行时默认播放一个 0.6 秒周期，`Direction` 决定朝向，游戏控制弹体位移。Demo 的 **Bullet Tracer** 按钮演示如何跟随移动锚点。[动图](docs/media/bullet-tracer.gif) · [逐帧对照](docs/media/bullet-tracer-comparison.png)

**Cannon Shot（火炮发射）** 以炮口下方的地面为原点，铁弹沿弧线飞出，炮烟在原地翻卷、消散。用 **Muzzle Height (px)** 设置炮口高度（8–24 像素，默认 12），用 **Smoke Palette** 和 **Iron Palette** 调整炮烟和铁弹配色。`Direction.x` 为负时朝左发射。用 `Upper` 绑定角色可将整段效果显示在身前。简化档保留炮口闪光和炮弹，省去炮烟与火星。默认播放时长为 3.8 秒。可在 Demo 中点击 **Cannon Shot** 预览。[动图](docs/media/cannonball.gif) · [逐帧对照](docs/media/cannonball-comparison.png)

**Energy Disc（能量飞盘）** 以圆心为锚点，默认每次播放一个 0.5 秒周期。用 **Disc Radius (px)** 和 **Teeth** 调整半径和齿数，默认半径 9 像素、8 个齿。完整档的 **Spark Drift (px/s)** 控制火花向后飘散的速度，默认输入为 220。简化档保留旋转锯齿、螺旋内芯、电弧和光晕，省去火花与速度线。用 `Direction` 设置朝向，在游戏中移动锚点即可控制飞行轨迹。可在 Demo 中点击 **Energy Disc** 预览。[动图](docs/media/energy-disc.gif) · [逐帧对照](docs/media/energy-disc-comparison.png)

**Signal Flare（信号弹）** 从地面升空，0.85 秒后爆开成红色星光，悬停燃烧 3.1 秒，火星落下，余烟逐渐散去。在 **Burst Height (px)** 中设置爆开高度（80–180 像素，默认 150），用 **Smoke Palette** 调整烟雾配色。绑定角色时，选择 `Upper` 可让信号弹从脚底升起并显示在角色前方。简化档保留升空、爆闪和星光，省去烟雾和火星。三档默认都在 5 秒时结束。可在 Demo 中点击 **Signal Flare** 预览。[动图](docs/media/flare.gif) · [逐帧对照](docs/media/flare-comparison.png)

**Homing Missile（追踪导弹）** 在播放开始时锁定目标脚底，沿预设弧线加速俯冲，1.15 秒后命中。目标随后移动时，落点保持在原处。用 `Middle` 绑定目标，焦痕和远侧冲击环会被角色遮挡，近侧冲击环与爆炸绘制在身前。可分别调整弹体金属、烟雾和碎石配色。简化档保留弹体、喷焰、爆闪、冲击环和焦痕。三档默认都在 3.8 秒时结束。在 Demo 中点击 **Homing Missile** 可查看遮挡效果。[动图](docs/media/homing-missile.gif) · [逐帧对照](docs/media/homing-missile-comparison.png) · [角色分层](docs/media/homing-missile-layers.png)

**Laser Bolt（激光弹）** 以弹头为锚点，白热光芯外的红色光带向后脉动。用 **Beam Length (px)** 调整光束长度（12–96 像素，默认 40）。完整档带有螺旋火花和断续拖尾，简化档保留脉冲、弹头闪光和光晕。运行时默认播放一个 0.5 秒周期。用 `Direction` 设置朝向，在游戏中移动锚点控制飞行。Demo 中的 **Laser Bolt** 按钮可预览移动效果。[动图](docs/media/laser-bolt.gif) · [逐帧对照](docs/media/laser-bolt-comparison.png)

**Magic Missile（魔法飞弹）** 从施法者脚底向上偏移 **Launch Height (px)**（默认 26），蓄力 0.2 秒后沿波浪轨迹飞行 0.62 秒，拖出翻转的紫色光带。**Reach (px)** 默认 112，改变射程时飞行时间保持不变。将 `Direction.x` 设为负值可向左发射。简化档保留光球、光带、命中闪光和扩散光环，省去装饰粒子。三档默认都在 1.9 秒时结束。可在 Demo 中点击 **Magic Missile** 预览。[动图](docs/media/magic-missile.gif) · [逐帧对照](docs/media/magic-missile-comparison.png)

**Pistol Shot（手枪单发）** 在枪口闪光两帧，随后烟雾向上回卷，弹壳向后抛出、落地反弹。将锚点放在枪口正下方的地面，用 **Muzzle Height (px)** 调整离地高度（12–32，默认 26）。将 `Direction.x` 设为负值可向左开火。**Palette**、**Smoke Palette** 和 **Brass Palette** 分别控制火光、烟雾和弹壳颜色。简化档只保留枪口闪光和余晖，三档默认均在 1.8 秒结束。Demo 中选择 **Pistol Shot** 查看单发，选择 **Pistol Shots** 查看带曳光和命中的三连射。[动图](docs/media/muzzle-pistol.gif) · [逐帧对照](docs/media/muzzle-pistol-comparison.png)

**Shotgun Blast（霰弹枪射击）** 从枪口喷出扇形火焰和十道弹丸曳光，浓烟向前翻滚。开火 0.42 秒后，红色弹壳向后抛出、落地反弹。将锚点放在枪口正下方的地面。**Muzzle Height (px)** 可调范围为 18–32，默认 26。将 `Direction.x` 设为负值可向左开火。**Palette**、**Smoke Palette** 和 **Shell Palette** 分别控制火光、烟雾和弹壳颜色。简化档保留扇形火焰和余晖。三档默认均在 3.2 秒结束。可在 Demo 中选择 **Shotgun Blast** 预览。[动图](docs/media/muzzle-shotgun.gif) · [逐帧对照](docs/media/muzzle-shotgun-comparison.png)

**SMG Burst（冲锋枪连射）** 默认每秒开火 12 次，每发的枪口火焰形状都有变化。烟雾会从前两轮延续到当前画面，弹壳向后抛出并在地面反弹。将锚点放在枪口正下方的地面，用 **Muzzle Height (px)** 调整离地高度（12–32，默认 26）。将 `Direction.x` 设为负值可向左开火。**Palette**、**Smoke Palette** 和 **Brass Palette** 分别控制火光、烟雾和弹壳颜色。简化档保留闪光和余晖。运行时每次播放一轮，默认 1 秒。在 Effect Library 中开启循环可连续预览，Demo 中选择 **SMG Burst** 查看一轮。[动图](docs/media/muzzle-smg.gif) · [逐帧对照](docs/media/muzzle-smg-comparison.png)

**Plasma Shot（等离子弹）** 的弹核持续翻滚，边缘跃动着电弧，尾迹逐渐收窄并分离出发光液滴。**Core Size (px)** 控制弹核尺寸（3–10，默认 6），**Spark Speed** 控制完整档火星向后漂移的速度（0–400 像素/秒，默认 200）。游戏通过锚点控制弹体移动，`Direction` 决定朝向。简化档保留弹核、尾迹和脉冲光晕。默认一轮 0.8 秒，可在 Effect Library 中循环预览，或在 Demo 中选择 **Plasma Shot** 查看移动效果。[动图](docs/media/plasma-shot.gif) · [逐帧对照](docs/media/plasma-shot-comparison.png)

**Rocket（火箭）** 的喷口随尾焰闪烁，烟雾从喷口向后翻滚，火星逐渐下落。**Wake Speed** 控制完整档尾流向后漂移的速度（0–300 像素/秒，默认 120）。用锚点控制火箭移动，`Direction` 决定朝向。可分别调整火焰、金属、涂装和烟雾配色。简化档保留弹体、喷焰和光晕。默认一轮 1.2 秒，在 Effect Library 中开启循环可连续预览。Demo 中选择 **Rocket** 查看飞行，选择 **Rocket Launcher** 查看发射到爆炸的完整动作。[动图](docs/media/rocket.gif) · [逐帧对照](docs/media/rocket-comparison.png)

**EMP Blast（电磁脉冲爆发）** 在脚下蓄力，0.42 秒时放电。蓝色穹顶向外扩张，扫描线滚过表面，穹顶在频闪后碎成下落的像素。选择 Demo 中的 **EMP Blast** 可查看角色分层。烟雾和地面光环的远侧在角色身后，半透明穹顶和电弧在身前。在 Effect Library 的 **Sci-Fi** 分类中，可用 **Radius (px)** 调整半径（16–56 像素，默认 56），用 **Fringe Color** 调整边缘色。简化档保留蓄力、冲击环、穹顶、扫描线和闪光。三档播放时长均为 3.2 秒。[动图](docs/media/emp-blast.gif) · [逐帧对照](docs/media/emp-blast-comparison.png)

**Energy Core（能量核心）** 每轮 2.4 秒，核心随两次强脉冲向外释放冲击环，电弧击中金属笼后迸出火星。在 Effect Library 的 **Sci-Fi** 分类中开启循环，可分别调整核心和钢材配色。选择 Demo 中的 **Energy Core**，可以看到两条倾斜光轨和金属笼在角色前后的遮挡关系。简化档保留笼体、脉冲、光轨和冲击环。[动图](docs/media/energy-core.gif) · [逐帧对照](docs/media/energy-core-comparison.png)

**Force Field（力场护盾）** 每轮 2.4 秒。第一发曳光弹击中六边形护盾，裂纹沿弧面扩散。第二发打在较低处，激起较弱的波纹。在 Effect Library 的 **Sci-Fi** 分类中可调节半径（24–62 像素，默认 44）和护盾、火星配色。选择 Demo 中的 **Force Field** 查看角色前后的护盾与脚环，以及两次受击动作。简化档保留护盾、曳光弹、波纹和闪光。[动图](docs/media/force-field.gif) · [逐帧对照](docs/media/force-field-comparison.png)

**Glitch（信号故障）** 每轮 2.4 秒。扫描线掠过角色，三次干扰让红青残影分离、像素行错位。简化档保留分色、错行、扫描线和闪光。打开 Effect Library 的 **Sci-Fi > Glitch** 可用默认小人预览，或在 Demo 中点击 **Glitch** 查看角色随干扰抽动的效果。[动图](docs/media/glitch.gif) · [逐帧对照](docs/media/glitch-comparison.png)

运行时将 `actor` 设为角色的 `SpriteRenderer`，绘制模式选 **Simple**，纹理开启 **Read/Write**。Glitch 会临时替换角色画面，播放结束或停止时恢复。未绑定角色时没有可绘制的身体。若纹理不可读、精灵超出画布或质量为 Off，角色保持原样。角色动作由游戏控制。

```csharp
player.Play(PixelFxLibrary.Glitch, context: new PixelFxContext
{
    Binding = new PixelFxActorBinding(actor, PixelFxLayer.Upper)
});
```

**Hologram（全息投影）** 每轮 4 秒。地面投影仪托起旋转的线框水晶，扫描光带向上扫过两次，期间出现三次短暂的闪烁和错行。在 **Effect Library > Sci-Fi > Hologram** 中，用 **Palette** 调整投影光色，**Steel Palette** 调整底座，**Split Color** 调整错行边缘的分色。简化档省去光锥内上升的光点。点击 Demo 的 **Hologram** 可查看投影与角色的相对位置。[动图](docs/media/hologram.gif) · [逐帧对照](docs/media/hologram-comparison.png)

**Jetpack（喷气背包）** 每轮 2 秒。双喷口的火焰中有明暗起伏的菱形亮斑，飞出的火团逐渐冷却成烟。在 **Effect Library > Sci-Fi > Jetpack** 中，**Flame Length (px)** 可调喷焰长度（12–36 像素，默认 26），**Palette** 和 **Steel Palette** 分别控制喷焰和金属背包的颜色。简化档保留喷焰、亮斑和光晕，省略火团、烟雾、火星和余烬。点击 Demo 的 **Jetpack** 可查看背包在角色躯干上的位置。[动图](docs/media/jetpack.gif) · [逐帧对照](docs/media/jetpack-comparison.png)

**Laser Grid（激光栅栏）** 每轮 3 秒。三条横向激光沿立柱升降，两条斜向光束扫过地面，留下逐渐冷却的灼痕。光束交叉时会闪亮，穿过薄雾时会照亮浮尘。在 **Effect Library > Sci-Fi > Laser Grid** 中，**Palette** 和 **Steel Palette** 分别控制激光与立柱的颜色。简化档保留光束、交点闪光和地面灼痕，省去雾气、浮尘、烟和火星。点击 Demo 的 **Laser Grid** 可查看栅栏与角色脚底的对齐效果。[动图](docs/media/laser-grid.gif) · [逐帧对照](docs/media/laser-grid-comparison.png)

**Scanner（扫描仪）** 每轮 3.2 秒。四角锁定角色后，扫描线从头扫到脚，沿轮廓留下逐渐变暗的绿光。读数从百分比变为 `OK`，随后锁定框消退。简化档省去轮廓两侧的粒子。打开 **Effect Library > Sci-Fi > Scanner** 可用默认小人预览，点击 Demo 的 **Scanner** 可查看角色动作。[动图](docs/media/scanner.gif) · [逐帧对照](docs/media/scanner-comparison.png)

运行时使用 `PixelFxLibrary.Scanner`，通过 `new PixelFxActorBinding(actor, PixelFxLayer.Upper)` 绑定角色。`actor` 需要使用 **Simple** 模式的 `SpriteRenderer`，纹理需启用 **Read/Write**。扫描层以脚底为锚点，角色始终可见。未绑定角色、遮罩不可读或精灵超出画布时会跳过扫描。

**Teleporter Pad（传送平台）** 每轮 2.4 秒。光环从脚底升起，远弧被角色挡住，近弧从角色身前经过。在 **Effect Library > Sci-Fi > Teleporter Pad** 中，用 **Palette** 调整光色，用 **Steel Palette** 调整金属底座。绑定角色时选择 `PixelFxLayer.Middle`，默认锚点在脚底。简化档保留底座、光柱、光环和脉冲光，省去上升的光丝和粒子。点击 Demo 的 **Teleporter Pad** 可查看角色站在光环中的效果。[动图](docs/media/teleporter-pad.gif) · [角色分层](docs/media/teleporter-pad-layered.png) · [逐帧对照](docs/media/teleporter-pad-comparison.png)

**Tractor Beam（牵引光束）** 每轮 3 秒。悬浮舱从地面吸起碎石，碎石沿光锥盘旋上升，交替经过角色身后和身前。选择 Demo 的 **Tractor Beam** 查看分层，或在 **Effect Library > Sci-Fi > Tractor Beam** 中用 **Palette**、**Hull Palette** 和 **Stone Palette** 分别调整光束、舱体和碎石的颜色。绑定角色时使用 `PixelFxLayer.Middle`，默认锚点在脚底。简化档保留悬浮舱、光锥、上升光环、碎石和镜头闪光，省去扬尘、细小砂砾、拖尾和光点。[动图](docs/media/tractor-beam.gif) · [角色分层](docs/media/tractor-beam-layered.png) · [逐帧对照](docs/media/tractor-beam-comparison.png)

**Warp In（传送降临）** 持续 3 秒。光柱落地后，扫描线从头到脚画出角色，像素从白热逐渐恢复为角色原色。默认速度下，第 55 帧交还原精灵，光环和火花继续消散。选择 Demo 的 **Warp In**，或在 **Effect Library > Sci-Fi > Warp In** 中用 **Beam Half Width** 调整光柱半宽（默认 15 像素）。运行时用 `PixelFxLayer.Middle` 绑定脚底，逐行显形需要使用 Simple 模式且纹理可读的 `SpriteRenderer`。无可用遮罩时保留独立光效。简化档保留扫描、显形和分层光环。[动图](docs/media/warp-in.gif) · [角色分层](docs/media/warp-in-layered.png) · [逐帧对照](docs/media/warp-in-comparison.png)

**Warp Out（传送离场）** 持续 2.6 秒。脚下的光环收紧后，角色闪白，从头到脚散成像素，随光柱升空。选择 Demo 的 **Warp Out** 或在 **Effect Library > Sci-Fi > Warp Out** 预览。使用 `PixelFxLayer.Middle` 绑定脚底。逐像素消散需要使用 Simple 模式且纹理可读的 `SpriteRenderer`。简化档保留消散动作，省去装饰粒子和拖线。特效停止或结束时会恢复原精灵的可见状态。需要角色真正离场时，由游戏在播放完成后隐藏或回收角色。[动图](docs/media/warp-out.gif) · [角色分层](docs/media/warp-out-layered.png) · [逐帧对照](docs/media/warp-out-comparison.png)

**Black Hole（黑洞）** 每轮 4 秒。吸积盘的远侧在暗核上方弯成拱形，碎石盘旋靠近时逐渐拉成长条，最后在光环处闪灭。选择 Demo 的 **Black Hole** 查看角色分层，或在 **Effect Library > Shadow > Black Hole** 中用 **Palette** 和 **Stone Palette** 分别调整盘面与碎石的颜色。使用 `PixelFxLayer.Middle` 绑定脚底时，地面和黑洞的光晕在角色身后，吸积盘与碎石在身前。简化档保留暗核、吸积盘和每轮两次的光环脉冲。[动图](docs/media/black-hole.gif) · [角色分层](docs/media/black-hole-layered.png) · [逐帧对照](docs/media/black-hole-comparison.png)

**Curse（诅咒）** 持续 3.4 秒。骷髅在头顶落下，眼窝燃起紫焰，紫色沿角色轮廓从头蔓延到脚，随后骷髅碎裂。可在 Demo 中点击 **Curse**，或在 **Effect Library > Shadow > Curse** 中用 **Palette** 和 **Bone Palette** 分别调整紫焰与骨色。用 `PixelFxLayer.Middle` 绑定脚底，烟尘在角色身后，骷髅和碎骨在身前。身体染色和描边需要使用可读纹理的 Simple 模式 `SpriteRenderer`。简化档保留骷髅、眼焰、染色和闪光，省略装饰粒子。[动图](docs/media/curse.gif) · [角色分层](docs/media/curse-layered.png) · [逐帧对照](docs/media/curse-comparison.png)

**Dark Explosion（暗影爆炸）** 持续 3.8 秒。微粒向暗核聚拢，黑星在紫白闪光中展开。冲击波触地后沿地面扩散，燃烧的黑球向内坍缩，最后闪亮一次，留下缓慢消散的烟柱。在 Demo 点击 **Dark Explosion**，或在 **Effect Library** 搜索同名特效。用 `PixelFxLayer.Middle` 绑定脚底，远侧冲击环和烟雾在角色身后，近侧冲击环、黑球和碎片在身前。简化档保留聚能、黑星、球体、冲击环和闪光。[动图](docs/media/dark-explosion.gif) · [角色分层](docs/media/dark-explosion-layered.png) · [逐帧对照](docs/media/dark-explosion-comparison.png)

**Eclipse（日食）** 每轮 4 秒。星点在月面周围闪烁，30 束弯曲的光芒随日冕明暗伸缩，右上缘的亮珠每轮闪耀两次。在 **Effect Library** 搜索 **Eclipse**，用 **Palette** 调整月面与紫色光晕，用 **Pearl Palette** 调整日冕和亮珠。锚点位于月心。Demo 中的角色位于月心左侧 20 像素，方便观察 `PixelFxLayer.Middle` 下角色身后的星光和身前的月面。简化档保留月面、内日冕、外层光晕和亮珠，省去星点与长光束。[动图](docs/media/eclipse.gif) · [角色分层](docs/media/eclipse-layered.png) · [逐帧对照](docs/media/eclipse-comparison.png)

**Grasping Hands（暗影之手）** 持续 3.1 秒。四只手先后从脚下的暗池伸出，手指收紧时亮起光环，回撤时重新张开。墨滴落入池中激起涟漪，落在池外则留下墨点。可在 Demo 点击 **Grasping Hands**，或在 **Effect Library** 中搜索同名特效。用 `PixelFxLayer.Middle` 绑定脚底，暗池和两条较高的手臂在角色身后，近处的双手和飞溅的墨滴在身前。简化档保留暗池、四只手、抓握光环和闪光。[动图](docs/media/grasping-hands.gif) · [角色分层](docs/media/grasping-hands-layered.png) · [逐帧对照](docs/media/grasping-hands-comparison.png)

**XP Orb（经验球）** 经验球沿 8 字轨迹飞行，弧形拖尾逐渐收窄，地面光斑跟着移动。[动图](docs/media/xp-orb.gif) · [质量对照](docs/media/xp-orb-quality.png) · [逐帧对照](docs/media/xp-orb-comparison.png)

**Power Star（能量星）** 五角星随节奏摆动、膨胀，身后的光束缓缓旋转，星尖甩出弧形火花。[动图](docs/media/power-star.gif) · [质量对照](docs/media/power-star-quality.png) · [逐帧对照](docs/media/power-star-comparison.png)

**Potion（魔法药水）** 玻璃药瓶悬浮轻摇，药液随之晃动。气泡在液面破裂，瓶塞上方飘起微光。[动图](docs/media/potion.gif) · [质量对照](docs/media/potion-quality.png) · [逐帧对照](docs/media/potion-comparison.png)

**Loot Beam（战利品光柱）** 光柱从落地的剑上升起，两道光环沿地面扩散，亮光先后掠过光柱和剑刃。[动图](docs/media/loot-beam.gif) · [质量对照](docs/media/loot-beam-quality.png) · [逐帧对照](docs/media/loot-beam-comparison.png)

**Key Glint（银钥闪光）** 悬浮的银钥匙轻轻摇摆，一道高光从匙环滑向齿尖，迸出随重力下落的火星。[动图](docs/media/key-glint.gif) · [质量对照](docs/media/key-glint-quality.png) · [逐帧对照](docs/media/key-glint-comparison.png)

**Heart Pickup（爱心拾取）** 爱心一强一弱地跳动，亮环随主拍扩散，小爱心从角色身后升起。[动图](docs/media/heart-pickup.gif) · [质量对照](docs/media/heart-pickup-quality.png) · [逐帧对照](docs/media/heart-pickup-comparison.png)

**Gem Spin（旋转宝石）** 红宝石悬浮旋转，切面依次亮起，折射出的光斑在地面滑动。[动图](docs/media/gem-spin.gif) · [质量对照](docs/media/gem-spin-quality.png) · [逐帧对照](docs/media/gem-spin-comparison.png)

**Crystal Shard（水晶碎片）** 琥珀色晶体轻轻摆动，光沿裂纹爬到断面迸出火星。三片碎晶在角色前后绕行。[动图](docs/media/crystal-shard.gif) · [质量对照](docs/media/crystal-shard-quality.png) · [逐帧对照](docs/media/crystal-shard-comparison.png)

**Collect Burst（拾取迸光）** 拾取瞬间闪出十字光和两道光环。星点沿弧线飞出，逐渐减速、闪烁并消失。[动图](docs/media/collect-burst.gif) · [质量对照](docs/media/collect-burst-quality.png) · [逐帧对照](docs/media/collect-burst-comparison.png)

**Coin Spin（旋转金币）** 金币上下悬浮，旋转时可见浮雕、齿纹和扫过币面的高光。投影跟随转角收窄。[动图](docs/media/coin-spin.gif) · [质量对照](docs/media/coin-spin-quality.png) · [逐帧对照](docs/media/coin-spin-comparison.png)

**Chest Open（宝箱开启）** 箱盖震动后弹开，金币和宝石落地反弹，从外向内依次被拾取。可调金币数、金色和木材配色。[动图](docs/media/chest-open.gif) · [质量对照](docs/media/chest-open-quality.png) · [逐帧对照](docs/media/chest-open-comparison.png)

**Vine Whip（藤鞭）** 带刺藤条从地面卷起，向前抽击，甩出汁液和叶片后缩回地下。可调方向、藤条、倒刺和泥土配色。[动图](docs/media/vine-whip.gif) · [质量对照](docs/media/vine-whip-quality.png) · [逐帧对照](docs/media/vine-whip-comparison.png)

**Toxic Puddle（剧毒泥潭）** 油膜在发光毒池上流动，气泡鼓起、拉伸再爆开。可调池面半宽和油膜配色。[动图](docs/media/toxic-puddle.gif) · [质量对照](docs/media/toxic-puddle-quality.png) · [逐帧对照](docs/media/toxic-puddle-comparison.png)

**Tornado（龙卷风）** 风带绕着弯曲的漏斗旋转，碎石和落叶从地面卷向云顶。可调高度，云顶每轮闪电两次。[动图](docs/media/tornado.gif) · [质量对照](docs/media/tornado-quality.png) · [逐帧对照](docs/media/tornado-comparison.png)

**Thorns（荆棘突刺）** 发光裂缝向前延伸，带倒钩的荆棘依次破土、长叶再沉下。可调整朝向和荆棘数量。[动图](docs/media/thorns.gif) · [质量对照](docs/media/thorns-quality.png) · [逐帧对照](docs/media/thorns-comparison.png)

**Spore Burst（孢子爆发）** 蘑菇鼓起菌盖，菌褶发亮后喷出孢子云。孢子、菌盖与菌柄可分别配色。[动图](docs/media/spore-burst.gif) · [质量对照](docs/media/spore-burst-quality.png) · [逐帧对照](docs/media/spore-burst-comparison.png)

**Root Snare（树根缠绕）** 五条树根从脚下钻出，绕腿收紧，长出嫩叶后闪白碎裂。树皮与嫩叶可分别配色。[动图](docs/media/root-snare.gif) · [质量对照](docs/media/root-snare-quality.png) · [逐帧对照](docs/media/root-snare-comparison.png)

**Quake（地震）** 地面连震三次，发光裂缝向两侧延伸，石板弹起又沉回地面。可调裂缝延伸距离、岩石和发光色板。[动图](docs/media/quake.gif) · [质量对照](docs/media/quake-quality.png) · [逐帧对照](docs/media/quake-comparison.png)

**Poison Cloud（毒雾）** 三层毒雾贴地铺开，边缘卷曲，烟带向上翻转。扩散范围可调。[动图](docs/media/poison-cloud.gif) · [质量对照](docs/media/poison-cloud-quality.png) · [逐帧对照](docs/media/poison-cloud-comparison.png)

**Leaf Storm（落叶风暴）** 三色树叶随风绕角色盘旋上升，翻转时闪光。风带与地面浮尘各自按深度穿过角色前后。[动图](docs/media/leaf-storm.gif) · [质量对照](docs/media/leaf-storm-quality.png) · [逐帧对照](docs/media/leaf-storm-comparison.png)

**Healing Bloom（治愈之花）** 嫩芽破土，六片花瓣围绕金色花心展开，随后翻转升空。茎叶、花瓣和花心可分别配色。[动图](docs/media/healing-bloom.gif) · [质量对照](docs/media/healing-bloom-quality.png) · [逐帧对照](docs/media/healing-bloom-comparison.png)

**Earth Spike（地刺）** 地面裂开，主刺和两片侧刺依次升起，随后沿石脊裂成两半并从顶部崩落。可调高度、石色和裂缝发光色。[动图](docs/media/earth-spike.gif) · [质量对照](docs/media/earth-spike-quality.png) · [逐帧对照](docs/media/earth-spike-comparison.png)

**Boulder（巨石）** 带苔藓的巨石旋转飞出，撞地时碎裂成石块和砂砾。石块反弹扬尘，冲击环沿地面扩散。调节半径会改变落点。[动图](docs/media/boulder.gif) · [质量对照](docs/media/boulder-quality.png) · [逐帧对照](docs/media/boulder-comparison.png)

**Acid Splash（酸液飞溅）** 酸液落地时溅起一圈尖刺，液滴落下后留下焦痕。酸液逐渐沸腾蒸干，露出被腐蚀的地面。[动图](docs/media/acid-splash.gif) · [质量对照](docs/media/acid-splash-quality.png) · [逐帧对照](docs/media/acid-splash-comparison.png)

**Wisp（鬼火）** 鬼火沿八字漂浮，视线跟随飞行方向。三束尾焰随速度伸展，靠近地面时冷光变亮。悬浮高度可调。[动图](docs/media/wisp.gif) · [质量对照](docs/media/wisp-quality.png) · [逐帧对照](docs/media/wisp-comparison.png)

**Snake（蛇）** 蛇身的起伏从颈部传向尾尖，鳞片和金色腹纹随之明暗变化。蛇头抬起吐信，身体触地时带起薄尘。[动图](docs/media/snake.gif) · [质量对照](docs/media/snake-quality.png) · [逐帧对照](docs/media/snake-comparison.png)

**Slime（史莱姆）** 史莱姆蓄力弹起，黏丝拉长后断开。落地时身体摊平，飞溅的液滴沿地面慢慢汇回。跳跃高度可调。[动图](docs/media/slime.gif) · [质量对照](docs/media/slime-quality.png) · [逐帧对照](docs/media/slime-comparison.png)

**Jellyfish（水母）** 水母每轮收缩两次，伞盖透出内光，九条触手和四条口腕随水流后摆。[动图](docs/media/jellyfish.gif) · [质量对照](docs/media/jellyfish-quality.png) · [逐帧对照](docs/media/jellyfish-comparison.png)

**Ghost（幽灵）** 幽灵左右张望，半透明的下摆随着漂移依次起伏。调节悬浮高度时，地面阴影和冷光也随之变化。[动图](docs/media/ghost.gif) · [质量对照](docs/media/ghost-quality.png) · [逐帧对照](docs/media/ghost-comparison.png)

**Frog（青蛙）** 青蛙鼓起喉囊，蹲低后跳起，伸舌捕蝇。落地时身体回弹，扬起一小团灰尘。[动图](docs/media/frog.gif) · [质量对照](docs/media/frog-quality.png) · [逐帧对照](docs/media/frog-comparison.png)

**Flying Skull（飞行骷髅）** 飞行骷髅沿八字悬浮，下颌颤动后张嘴喷火。可调悬浮高度，也可关闭地面阴影、暖光和反弹火星。[动图](docs/media/flying-skull.gif) · [质量对照](docs/media/flying-skull-quality.png) · [逐帧对照](docs/media/flying-skull-comparison.png)

**Fish School（鱼群）** 七条鱼分两排逆流摆尾，其中一条突然冲出又慢慢归队。气泡从鱼嘴升起，水面折射的光纹扫过鱼身。[动图](docs/media/fish-school.gif) · [质量对照](docs/media/fish-school-quality.png) · [逐帧对照](docs/media/fish-school-comparison.png)

**Eyeball（悬浮眼球）** 悬浮眼球转动视线，眨眼时虹膜光随眼睑闭合而熄灭，后方神经随浮动摆动。调节悬浮高度时阴影留在地面。[动图](docs/media/eyeball.gif) · [质量对照](docs/media/eyeball-quality.png) · [逐帧对照](docs/media/eyeball-comparison.png)

**Butterfly（蝴蝶）** 蝴蝶交替振翅和滑翔，蓝色翅脉与金色眼斑随双翼开合。发光的粉尘沿飞行轨迹缓缓落下。[动图](docs/media/butterfly.gif) · [质量对照](docs/media/butterfly-quality.png) · [逐帧对照](docs/media/butterfly-comparison.png)

**Bird（鸣鸟）** 鸣鸟连续振翅四次后展翅滑翔，尾羽随之张合。一片羽毛从身后摇晃着落下。[动图](docs/media/bird.gif) · [质量对照](docs/media/bird-quality.png) · [逐帧对照](docs/media/bird-comparison.png)

**Bat（蝙蝠）** 蝙蝠沿八字轨迹飞行，四种翼姿交替下拍，红眼拖出两道浅光。身体和眼睛可以分别调色。[动图](docs/media/bat.gif) · [质量对照](docs/media/bat-quality.png) · [逐帧对照](docs/media/bat-comparison.png)

**Time Stop（时间停止）** 钟面弹开，秒针越跳越慢，光点与波纹凝在半空。颜色褪成冷灰，裂纹从表盘散开，碎片落地弹起。[动图](docs/media/time-stop.gif) · [质量对照](docs/media/time-stop-quality.png) · [逐帧对照](docs/media/time-stop-comparison.png)

**Star Fall（群星坠落）** 十一颗星斜向坠落，明亮的星头拖出细长的紫色光尾。落点依次闪亮，波纹在地面展开，光痕渐渐冷却。[动图](docs/media/star-fall.gif) · [质量对照](docs/media/star-fall-quality.png) · [逐帧对照](docs/media/star-fall-comparison.png)

**Rune Circle（符文法阵）** 十二枚符文沿脚下的圆环转动，内侧方框反向旋转。两颗追光依次点亮符文，细小光粒从环面升起。[动图](docs/media/rune-circle.gif) · [质量对照](docs/media/rune-circle-quality.png) · [逐帧对照](docs/media/rune-circle-comparison.png)

**Portal（奥术传送门）** 传送门边缘的两处亮点沿门框追逐，粒子被旋涡吸入。水平和垂直半径可以分别调节，门底始终贴近地面。[动图](docs/media/portal.gif) · [质量对照](docs/media/portal-quality.png) · [逐帧对照](docs/media/portal-comparison.png)

**Mana Burst（法力爆发）** 光点聚成白色球心，双环向外冲开，九枚符文飞出并依次迸裂。每枚符文消失前都会短暂亮起。[动图](docs/media/mana-burst.gif) · [质量对照](docs/media/mana-burst-quality.png) · [逐帧对照](docs/media/mana-burst-comparison.png)

**Blink Out（闪现退场）** 角色边缘的电光逐渐变亮，白色剪影收成一道细线后炸开。紫色残影留在光环后方，随后消散。[动图](docs/media/blink-out.gif) · [质量对照](docs/media/blink-out-quality.png) · [逐帧对照](docs/media/blink-out-comparison.png)

**Blink In（闪现入场）** 光点螺旋汇入一条竖线，展开成角色的白色剪影。落地时光环从脚下扩散，轮廓逐渐褪去。[动图](docs/media/blink-in.gif) · [质量对照](docs/media/blink-in-quality.png) · [逐帧对照](docs/media/blink-in-comparison.png)

**Arcane Orb（奥术宝珠）** 紫色玻璃球上下浮动，四条旋臂绕着白色球心转动。五颗光珠沿两条倾斜轨道交错穿行。[动图](docs/media/arcane-orb.gif) · [质量对照](docs/media/arcane-orb-quality.png) · [逐帧对照](docs/media/arcane-orb-comparison.png)

**Arcane Missiles（奥术飞弹）** 五枚紫色飞弹从手边依次散开，拖出双股光带，加速汇向锁定标记。每次命中都迸出十字闪光，地面映出短暂的紫光。[动图](docs/media/arcane-missiles.gif) · [质量对照](docs/media/arcane-missiles-quality.png) · [逐帧对照](docs/media/arcane-missiles-comparison.png)

**Arcane Beam（奥术光束）** 奥术光束从手边射出，三道光丝沿白色光芯旋绕。末端的冲击环不断扩散，火星回落，紫雾升腾。[动图](docs/media/arcane-beam.gif) · [质量对照](docs/media/arcane-beam-quality.png) · [逐帧对照](docs/media/arcane-beam-comparison.png)

**Storm（雷暴）** 两次落雷沿同一条通道击中湿地，映亮雨幕和积水，火星跳起后留下蒸汽。随后云层内部闪亮，细小闪电沿云底延伸。[动图](docs/media/storm.gif) · [质量对照](docs/media/storm-quality.png) · [逐帧对照](docs/media/storm-comparison.png)

**Snow（飘雪）** 远处的细雪逐渐隐去，近景雪晶在阵风中旋转，落到起伏的雪堆上后慢慢融化。[动图](docs/media/snow.gif) · [质量对照](docs/media/snow-quality.png) · [逐帧对照](docs/media/snow-comparison.png)

**Shooting Stars（流星雨）** 七颗流星先后划过夜空，两颗在燃尽前爆闪并分裂。流星消逝后，尾迹还会随风扭转、渐暗。夜空与流星可单独配色。[动图](docs/media/shooting-stars.gif) · [质量对照](docs/media/shooting-stars-quality.png) · [逐帧对照](docs/media/shooting-stars-comparison.png)

**Rain（斜雨）** 四层斜雨随风疏密变化，落在湿地上溅起水花，落进水洼则泛起两圈涟漪。雨量可在 0 到 2 之间调整，默认值为 1。[动图](docs/media/rain.gif) · [质量对照](docs/media/rain-quality.png) · [逐帧对照](docs/media/rain-comparison.png)

**God Rays（斜射光束）** 六束阳光斜照地面，光束随时间轻摆。前后景的尘埃穿过光束时亮起，离开后隐没。[动图](docs/media/god-rays.gif) · [质量对照](docs/media/god-rays-quality.png) · [逐帧对照](docs/media/god-rays-comparison.png)

**Fog（月夜薄雾）** 三层雾团缓缓掠过，浓雾上沿浮着一线月光。两层远雾在角色身后，近雾和流动更快的薄雾从身前穿过。[动图](docs/media/fog.gif) · [质量对照](docs/media/fog-quality.png) · [逐帧对照](docs/media/fog-comparison.png)

**Fireflies（萤火虫）** 32 只萤火虫各自明灭，近处的萤火虫会振翅、转向并留下短光迹。前后两排草尖会随虫群靠近而亮起。[动图](docs/media/fireflies.gif) · [质量对照](docs/media/fireflies-quality.png) · [逐帧对照](docs/media/fireflies-comparison.png)

**Falling Leaves（秋叶飘落）** 榉叶、枫叶和柳叶迎风摆动，翻面时露出浅色叶背，落地后渐隐。可分别调整秋橙、红色和金色三组配色。[动图](docs/media/falling-leaves.gif) · [质量对照](docs/media/falling-leaves-quality.png) · [逐帧对照](docs/media/falling-leaves-comparison.png)

**Clouds（月夜云层）** 三层云团以不同速度掠过月亮。云顶和内部轮廓靠近月亮时会镶上银边。[动图](docs/media/clouds.gif) · [质量对照](docs/media/clouds-quality.png) · [逐帧对照](docs/media/clouds-comparison.png)

**Cherry Blossoms（樱花飘落）** 两层樱花瓣随风翻转，迎光时闪白，落地后逐渐缩小。近景还会飘过旋转的五瓣花。[动图](docs/media/cherry-blossoms.gif) · [质量对照](docs/media/cherry-blossoms-quality.png) · [逐帧对照](docs/media/cherry-blossoms-comparison.png)

**Blizzard（暴风雪）** 阵风把三层雪线吹向右方，雪堆边缘卷起细雪。角色站在远处的风雪与近景雪幕之间。[动图](docs/media/blizzard.gif) · [质量对照](docs/media/blizzard-quality.png) · [逐帧对照](docs/media/blizzard-comparison.png)

**Aurora（极光）** 三层极光在星空中交叠起伏。光幕下沿和上方光束各有一组独立的七色色板。[动图](docs/media/aurora.gif) · [质量对照](docs/media/aurora-quality.png) · [逐帧对照](docs/media/aurora-comparison.png)

**Whirlpool（漩涡）** 三组螺旋水纹交叠成漩涡，泡沫向深色中心收拢。Demo 将整片水面放在角色脚下。[动图](docs/media/whirlpool.gif) · [质量对照](docs/media/whirlpool-quality.png) · [逐帧对照](docs/media/whirlpool-comparison.png)

**Wave Crash（浪花拍岸）** 涌浪向前卷起，浪尖落下溅起一片水花。泡沫沿水面继续推进，最后逐渐散去。[动图](docs/media/wave-crash.gif) · [质量对照](docs/media/wave-crash-quality.png) · [逐帧对照](docs/media/wave-crash-comparison.png)

**Waterfall（瀑布）** 水幕从岩石缺口倾泻而下，分成细流，在水池里激起泡沫和涟漪。可调整高度与半宽，也可隐藏岩壁。[动图](docs/media/waterfall.gif) · [质量对照](docs/media/waterfall-quality.png) · [逐帧对照](docs/media/waterfall-comparison.png)

**Water Orb（悬浮水球）** 半透明水球起伏悬浮，三道水流在内部旋转。水珠从下沿滴落，触地时激起涟漪。可调球体半径。[动图](docs/media/water-orb.gif) · [质量对照](docs/media/water-orb-quality.png) · [逐帧对照](docs/media/water-orb-comparison.png)

**Water Jet（高压水流）** 高压水流从喷口射出，途中逐渐下坠并碎成水珠。长度可调，朝向由播放方向控制。[动图](docs/media/water-jet.gif) · [质量对照](docs/media/water-jet-quality.png) · [逐帧对照](docs/media/water-jet-comparison.png)

**Splash（落水飞溅）** 石块入水后溅起一圈水冠，尖端断成水滴，中央水柱回弹，最后浮起三个气泡。可隐藏落石。[动图](docs/media/splash.gif) · [质量对照](docs/media/splash-quality.png) · [逐帧对照](docs/media/splash-comparison.png)

**Ripples（涟漪）** 每隔半秒，一颗水珠弹起，双层涟漪向外扩散。水面明暗随四圈波纹的坡度叠加而变化。[动图](docs/media/ripples.gif) · [质量对照](docs/media/ripples-quality.png) · [逐帧对照](docs/media/ripples-comparison.png)

**Rain Splash（雨滴溅水）** 八处雨滴落点依次激起水冠和回弹水柱，交叠的涟漪让灯光倒影左右摇动。[动图](docs/media/rain-splash.gif) · [质量对照](docs/media/rain-splash-quality.png) · [逐帧对照](docs/media/rain-splash-comparison.png)

**Geyser（间歇泉）** 水池短促喷涌后冲起水柱，泡沫从顶部翻落，水滴落地后再次弹起。可调喷柱高度。[动图](docs/media/geyser.gif) · [质量对照](docs/media/geyser-quality.png) · [逐帧对照](docs/media/geyser-comparison.png)

**Fountain（石池喷泉）** 石池中央的水柱分成十二股水弧，水珠沿弧线落下，在池面激起涟漪。池沿和水弧按远近分层。[动图](docs/media/fountain.gif) · [质量对照](docs/media/fountain-quality.png) · [逐帧对照](docs/media/fountain-comparison.png)

**Drip（岩尖滴水）** 水珠从石尖落入水洼，弹起后激起第二圈波纹。可隐藏石尖并调整滴落高度，落水时间随高度变化。[动图](docs/media/drip.gif) · [质量对照](docs/media/drip-quality.png) · [逐帧对照](docs/media/drip-comparison.png)

**Bubbles（水下气泡）** 气泡从三个石缝中冒出，上升时左右摇摆、逐渐膨胀，到水面鼓起再破裂。水底光斑在角色身后，气泡和波纹在前。[动图](docs/media/bubbles.gif) · [质量对照](docs/media/bubbles-quality.png) · [逐帧对照](docs/media/bubbles-comparison.png)

**Quest Complete（任务完成）** 缎带展开后逐字显示标题，金色印章落下并画出对勾，最后向中间收卷。文字、金色装饰和缎带配色可单独设置。[动图](docs/media/quest-complete.gif) · [质量对照](docs/media/quest-complete-quality.png) · [逐帧对照](docs/media/quest-complete-comparison.png)

**Level Up（升级）** 金色光柱从脚底升起，光环绕过角色，标题逐字落下。可编辑标题。可读精灵支持闪白、金色轮廓和粒子，角色跳跃与镜头震动由游戏控制。[动图](docs/media/level-up.gif) · [质量对照](docs/media/level-up-quality.png) · [逐帧对照](docs/media/level-up-comparison.png)

**Heart Lost（心形碎裂）** 红心受击后裂纹从凹口延伸至心尖，两半向相反方向翻落，留下逐渐淡出的空槽。[动图](docs/media/heart-lost.gif) · [质量对照](docs/media/heart-lost-quality.png) · [逐帧对照](docs/media/heart-lost-comparison.png)

**Health Bar Hit（血条受击）** 十格血条受击后闪白并下沉，损失的血量短暂停留后回缩。可分别调整受击前后的血量比例。[动图](docs/media/health-bar-hit.gif) · [质量对照](docs/media/health-bar-hit-quality.png) · [逐帧对照](docs/media/health-bar-hit-comparison.png)

**Exclamation（惊叹号）** 惊叹号从角色头顶弹出，左右闪动两次，摇晃后消失。以脚底为原点，可用变体调整高度。角色受惊动作和落地扬尘由游戏控制。[动图](docs/media/exclamation.gif) · [质量对照](docs/media/exclamation-quality.png) · [逐帧对照](docs/media/exclamation-comparison.png)

**Damage Number（伤害数字）** 伤害数字从命中点弹起，落地压扁后再跳一次，最后上浮淡出。可编辑带正负号的显示文字。[动图](docs/media/damage-number.gif) · [质量对照](docs/media/damage-number-quality.png) · [逐帧对照](docs/media/damage-number-comparison.png)

**Crit Number（暴击数字）** 暴击数字落在闪白的星芒上，标签随后盖下，金色高光扫过数字。数值和标签可单独编辑。[动图](docs/media/crit-number.gif) · [质量对照](docs/media/crit-number-quality.png) · [逐帧对照](docs/media/crit-number-comparison.png)

**Countdown（起跑倒计时）** 每拍 0.62 秒，发光圆弧随倒数缩短，最后炸开显示起跑提示。可设置起始数字 1 至 3、提示文字和两组配色。[动图](docs/media/countdown.gif) · [质量对照](docs/media/countdown-quality.png) · [逐帧对照](docs/media/countdown-comparison.png)

**Confetti（礼花彩纸）** 两侧礼花筒依次发射，彩纸翻转飘落，卷带跟着前端弯曲展开。烟雾在角色身后，彩纸与卷带落在前景。[动图](docs/media/confetti.gif) · [质量对照](docs/media/confetti-quality.png) · [逐帧对照](docs/media/confetti-comparison.png)

**Combo Counter（连击计数）** 连击数字和标签带着残影冲入画面，撞击后闪白，计时条耗尽时向右飞出。可设置连击数和标签。[动图](docs/media/combo-counter.gif) · [质量对照](docs/media/combo-counter-quality.png) · [逐帧对照](docs/media/combo-counter-comparison.png)

**Coin Collect（金币收集）** 金币弹起后逐枚沿弧线飞进计数器。可设置 1 至 12 枚金币和初始数值。地面圆环分前后两段，角色可站在环中。[动图](docs/media/coin-collect.gif) · [质量对照](docs/media/coin-collect-quality.png) · [逐帧对照](docs/media/coin-collect-comparison.png)

**Achievement（成就解锁）** 成就面板滑入后弹出奖章，金色高光扫过两行文字。Title 和 Text 支持原版像素字库中的拉丁字母、数字和部分标点。奖章和绶带可分别调色。[动图](docs/media/achievement.gif) · [质量对照](docs/media/achievement-quality.png) · [逐帧对照](docs/media/achievement-comparison.png)

**Star Iris（星形光圈）** 五角星带着金色光边旋转闭合，再反向旋开。焦点默认位于 (160, 96)，第 26 至 39 帧完全遮屏。[动图](docs/media/star-iris.gif) · [质量对照](docs/media/star-iris-quality.png) · [逐帧对照](docs/media/star-iris-comparison.png)

**Slash Wipe（斩切转场）** 第一刀扫过屏幕，第二刀沿斜线将遮盖面切开，两半错位后旋转离场。刀光和火花各有独立色板。第 14 至 32 帧完全遮屏。[动图](docs/media/slash-wipe.gif) · [质量对照](docs/media/slash-wipe-quality.png) · [逐帧对照](docs/media/slash-wipe-comparison.png)

**Shatter Wipe（玻璃碎裂转场）** 玻璃落下回弹，裂纹从撞击点扩散，碎片依次翻转落下。第 31 至 48 帧完全遮屏。[动图](docs/media/shatter-wipe.gif) · [质量对照](docs/media/shatter-wipe-quality.png) · [逐帧对照](docs/media/shatter-wipe-comparison.png)

**Pixel Dissolve（像素溶解）** 三种大小的方块成片亮起，白色边框冷却后遮住画面，再按另一种顺序收缩消失。第 26 至 35 帧完全遮屏。[动图](docs/media/pixel-dissolve.gif) · [质量对照](docs/media/pixel-dissolve-quality.png) · [逐帧对照](docs/media/pixel-dissolve-comparison.png)

**Iris（圆形光圈）** 光圈先收成一束暖光，再闭合、闪亮、弹开。Focus X 和 Focus Y 按画布左上角的像素坐标设置焦点，默认值为 (160, 100)。第 30 至 36 帧完全遮屏。[动图](docs/media/iris.gif) · [质量对照](docs/media/iris-quality.png) · [逐帧对照](docs/media/iris-comparison.png)

**Glitch Wipe（故障转场）** 条带以每秒 18 次的节奏错开、停顿和回跳，青色与洋红色沿断边分离。第 24 至 33 帧完全遮屏，可单独调整 Split Color。[动图](docs/media/glitch-wipe.gif) · [质量对照](docs/media/glitch-wipe-quality.png) · [逐帧对照](docs/media/glitch-wipe-comparison.png)

**Diamond Wipe（菱晶转场）** 错行排列的菱晶从左向右斜着合拢，棱线亮起后冷却，展开时晶尖再次闪光。第 22 至 37 帧完全遮屏。[动图](docs/media/diamond-wipe.gif) · [质量对照](docs/media/diamond-wipe-quality.png) · [逐帧对照](docs/media/diamond-wipe-comparison.png)

**CRT Off（显像管关机）** 画面收成发亮的横线和光点，重新亮起时扫过一道刷新带。第 17 至 31 帧完全遮屏，第 59 帧仍有原版的微弱余光，2 秒时清空。[动图](docs/media/crt-off.gif) · [质量对照](docs/media/crt-off-quality.png) · [逐帧对照](docs/media/crt-off-comparison.png)

**Burn Away（燃尽转场）** 火线从四周向内蔓延，焦黑的画面中浮现裂纹，随后从中心烧开。第 36 至 53 帧完全遮屏。[动图](docs/media/burn-away.gif) · [质量对照](docs/media/burn-away-quality.png) · [逐帧对照](docs/media/burn-away-comparison.png)

**Blinds（百叶窗）** 十二片百叶从上到下合拢，缝隙间的浮尘随光消失。第 18 至 35 帧完全遮屏，适合切换场景。可用 Cover Color 单独调整遮盖色。[动图](docs/media/blinds.gif) · [质量对照](docs/media/blinds-quality.png) · [逐帧对照](docs/media/blinds-comparison.png)

**Stunned（眩晕）** 三颗星星和两只小鸟每两秒绕头两圈，远侧变暗并被角色遮挡，近侧从角色前方掠过。用 `PixelFxLayer.Middle` 绑定脚底，轨道会跟随可读精灵的宽度和顶部。简化档保留转动、振翅和近侧闪光，省去拖尾和零散亮点。[动图](docs/media/stunned.gif) · [角色分层](docs/media/stunned-layered.png) · [逐帧对照](docs/media/stunned-comparison.png)

**Slowed（减速）** 玻璃钟面在角色身后每 0.6 秒跳动一次，指针回拉、弹出再落定。用 `PixelFxLayer.Middle` 绑定脚底。可读精灵带有浅色薄膜和延迟残影。简化档保留钟面和残影，省略慢落水滴和地面波纹。[动图](docs/media/slowed.gif) · [角色分层](docs/media/slowed-layered.png) · [逐帧对照](docs/media/slowed-comparison.png)

**Sleep（睡眠）** 三枚 Z 字在 2.4 秒内依次上浮，逐级变大，最后化为光点。以脚底作锚点，用 `PixelFxLayer.Upper` 在角色前方播放。可读精灵额外显示闭眼。简化档保留字母和呼吸光，省略光点和虚线拖尾。[动图](docs/media/sleep.gif) · [角色分层](docs/media/sleep-layered.png) · [逐帧对照](docs/media/sleep-comparison.png)

**Rage（狂怒）** 角色随两次心跳短暂震动，额角怒气符号随之放大，脚下裂纹亮起。用 `PixelFxLayer.Middle` 绑定脚底，可读且能放入画布的 Simple 精灵会在震动期间被替换。简化档省略热浪、蒸汽、火星和砂砾。[动图](docs/media/rage.gif) · [角色分层](docs/media/rage-layered.png) · [逐帧对照](docs/media/rage-comparison.png)

**Poisoned（中毒）** 每 0.8 秒毒发一次，绿色波纹沿身体上移，伤口延伸出暗色血管，两组水疱交替破裂。用 `PixelFxLayer.Middle` 绑定脚底，光环远侧被脚挡住，近侧盖住脚。角色需要可读且能放入画布的 Simple 精灵。简化档省略汗滴和飞溅。[动图](docs/media/poisoned.gif) · [角色分层](docs/media/poisoned-layered.png) · [逐帧对照](docs/media/poisoned-comparison.png)

**Petrified（石化）** 石化从脚底爬到头顶，0.95 秒后变成石像，1.75 秒出现裂纹，2.2 秒碎裂。用 `PixelFxLayer.Middle` 绑定脚底，需要可读且能放入画布的 Simple 精灵。简化档保留石化、裂纹、闪光和 18 块主要碎石。结束或停止时恢复原角色。[动图](docs/media/petrified.gif) · [角色分层](docs/media/petrified-layered.png) · [逐帧对照](docs/media/petrified-comparison.png)

**Haste（加速）** 面向右方的角色身后有三道逐渐变稀的残影，速度线从角色前后掠过。用 `PixelFxLayer.Middle` 绑定脚底，可读精灵会显示迎风亮边和条纹残影。简化档关闭扬尘，保留速度线和残影。[动图](docs/media/haste.gif) · [角色分层](docs/media/haste-layered.png) · [逐帧对照](docs/media/haste-comparison.png)

**Frozen（冰冻）** 角色每秒打一次冷颤，冰花从轮廓向内生长，肩头积雪，冰柱滴水。用 `PixelFxLayer.Middle` 绑定脚底，选择可读且能放入画布的 Simple 精灵。遮罩缺失或过大时保持原角色可见。简化档保留冰霜、抖动和冰柱，省略飘雪、水滴和哈气。[动图](docs/media/frozen.gif) · [角色分层](docs/media/frozen-layered.png) · [逐帧对照](docs/media/frozen-comparison.png)

**Cursed（诅咒）** 暗斑从脚底爬上身体，四股紫烟分前后两层升起。骷髅在 0.5 至 2.1 秒之间闪现。用 `PixelFxLayer.Middle` 绑定脚底，可读的 Simple 精灵会显示染色和灼亮的眼睛。简化档保留暗斑和骷髅，省去烟雾、重影和扫描线。[动图](docs/media/cursed.gif) · [角色分层](docs/media/cursed-layered.png) · [逐帧对照](docs/media/cursed-comparison.png)

**Confused（混乱）** 头顶螺旋每 2.4 秒转两圈，三个问号每隔 0.8 秒依次弹出。用 `PixelFxLayer.Middle` 绑定脚底，角色身后有光晕。可读精灵上识别到的眼睛每 0.4 秒换一次注视方向。简化档保留问号和螺旋，省略放射线和飘散的亮点。[动图](docs/media/confused.gif) · [角色分层](docs/media/confused-layered.png) · [逐帧对照](docs/media/confused-comparison.png)

**Charmed（魅惑）** 每 2.4 秒循环一次，头顶爱心交替强跳和轻跳，荡开两道心形波纹。用 `PixelFxLayer.Middle` 绑定角色脚底，小爱心从角色前后飘起。可读的 Simple 精灵还可显示眼神和腮红。简化档保留表情、主爱心和波纹。[动图](docs/media/charmed.gif) · [角色分层](docs/media/charmed-layered.png) · [逐帧对照](docs/media/charmed-comparison.png)

**Burning（燃烧）** 每次播放 1.2 秒，头部、肩膀、背部和袖口四处燃烧，每 0.6 秒闪白后转为橙色。用 `PixelFxLayer.Middle` 绑定可读的 Simple 精灵。烟雾和地面暖光在后，火舌、焦痕和火星在前。缺少遮罩时只留下地面暖光。简化档省略烟雾和火星。在 Effect Library 可分别调整火焰、焦痕和烟雾颜色。[动图](docs/media/burning.gif) · [角色分层](docs/media/burning-layered.png) · [逐帧对照](docs/media/burning-comparison.png)

**Bleeding（流血）** 每次播放一个 2.4 秒周期。角色在第 0 秒和第 1.2 秒短暂泛红，血滴沿三处伤口聚集、落下，在脚边溅开后逐渐变暗。在 Demo 点击 **Bleeding**，或在 **Effect Library** 搜索同名特效。可调整配色、光晕和速度并保存为变体。种子控制喷溅方向。用 `PixelFxLayer.Middle` 绑定可读的 Simple 精灵，血泊在角色脚后，伤口、染色和血滴在身前。换图或翻转精灵时，伤口会跟随轮廓。缺少可读遮罩时仅显示地面血泊和微光。简化档省略喷射和落地飞溅的小滴。角色动作、扣血和持续时间由游戏控制。[动图](docs/media/bleeding.gif) · [角色分层](docs/media/bleeding-layered.png) · [逐帧对照](docs/media/bleeding-comparison.png)

**Summon Rise（召唤升起）** 持续 4.6 秒。符文沿地面亮起，1.05 秒时地面裂开，角兽分两次撑起身体。双眼在 2.3 秒时闪亮，法阵从 3.4 秒开始熄灭，角兽从脚下逐渐消散。点击 Demo 的 **Summon Rise**，或在 **Effect Library** 搜索同名特效。符文、身体、角和石头的配色可分别调整并保存为变体。用 `PixelFxLayer.Middle` 绑定地面锚点，法阵与裂纹在角色身后，角兽、眼部闪光和碎石在身前。角兽由代码绘制，无需角色遮罩。简化档保留法阵、角兽与关键闪光。游戏负责生成实际角色。[动图](docs/media/summon-rise.gif) · [角色分层](docs/media/summon-rise-layered.png) · [逐帧对照](docs/media/summon-rise-comparison.png)

**Spawn Portal（召唤传送门）** 持续 3.8 秒。脚下的紫色裂隙张开成漩涡，两股烟雾涌出，1 秒时光柱喷发，五道光弹拖着烟尾向外飞散。门环从 1.9 秒开始收拢，2.22 秒时缩成一点白光。点击 Demo 的 **Spawn Portal**，或在 **Effect Library** 搜索同名特效。用 **Portal Half Width (px)** 调整半宽（12–32 像素，默认 28），可将半宽和配色保存为变体。用 `PixelFxLayer.Middle` 绑定脚底，远侧门环与漩涡在角色身后，近侧门环与光柱在身前。简化档保留漩涡、冲击环、光柱和闭合闪光。角色的生成时机由游戏控制。[动图](docs/media/spawn-portal.gif) · [角色分层](docs/media/spawn-portal-layered.png) · [逐帧对照](docs/media/spawn-portal-comparison.png)

**Soul Rise（灵魂升起）** 持续 3.2 秒。角色轮廓一亮，灵魂在 0.35 秒时离体，双腿逐渐收成摇曳的光尾，升到最高处后从下往上消散。原角色始终可见。点击 Demo 的 **Soul Rise**，或在 **Effect Library** 搜索同名特效。可用 **Rise Height (px)** 调整上升高度（8–72 像素，默认 50），并将配色和高度保存为变体。用 `PixelFxLayer.Middle` 绑定脚底，地面光和远侧半环在角色身后，近侧半环与灵魂在身前。灵魂取自可读的 Simple 精灵，缺少遮罩时仍会播放地面光环。简化档保留灵魂和光尾，省略星光粒子。角色倒下、扬尘和移除由游戏控制。[动图](docs/media/soul-rise.gif) · [角色分层](docs/media/soul-rise-layered.png) · [逐帧对照](docs/media/soul-rise-comparison.png)

**Shatter Death（冰碎死亡）** 持续 3.3 秒。冰霜从脚底爬升，0.50 秒封住角色，1.05 秒从胸口开裂，1.40 秒隐藏原精灵。下一帧冰壳爆开，带着角色配色的碎冰落地、弹跳并融化。点击 Demo 的 **Shatter Death** 或在 **Effect Library** 搜索同名特效。用 `PixelFxLayer.Middle` 绑定脚底，地霜与雾气在角色身后，冰壳和碎片在身前。需要可读的 Simple 精灵来生成冰壳。遮罩不可用时保留原角色。简化档保留冰壳和大块碎冰。播放结束或停止会释放角色的显示控制，死亡动作与角色移除由游戏负责。[动图](docs/media/shatter-death.gif) · [角色分层](docs/media/shatter-death-layered.png) · [逐帧对照](docs/media/shatter-death-comparison.png)

**Respawn Beam（重生光柱）** 持续 2.5 秒。光柱在 0.32 秒落地，扫描线从脚底向上逐行显现角色，第 42 帧恢复原精灵。点击 Demo 的 **Respawn Beam**，或在 **Effect Library** 搜索同名特效，调整 **Beam Half Width**（默认 15 像素）和配色后保存为变体。用 `PixelFxLayer.Middle` 绑定脚底，光柱在角色身后，地面双环、扫描线与火星在身前。使用可读的 Simple 精灵才能逐行重建角色。遮罩不可用时保留原角色和光柱。蹲下、起身动作及复活逻辑由游戏控制。[动图](docs/media/respawn-beam.gif) · [角色分层](docs/media/respawn-beam-layered.png) · [逐帧对照](docs/media/respawn-beam-comparison.png)

**Poof（烟雾消失）** 持续 1.6 秒。白光和圆环闪过，烟团向外弹开，随后浮起、缩小，最后几颗星星逐一熄灭。在 **Effect Library** 搜索 **Poof**，可以分别调整烟雾配色和 **Star Palette** 并保存为变体。点击 Demo 的 **Poof** 可查看角色分层。用 `PixelFxLayer.Middle` 绑定脚底，地面余光和尘土在角色身后，烟团与星星在身前。简化档保留闪光、圆环和主体烟团。角色何时隐藏由游戏控制。[动图](docs/media/poof.gif) · [角色分层](docs/media/poof-layered.png) · [逐帧对照](docs/media/poof-comparison.png)

**Egg Hatch（破壳孵化）** 持续 3.1 秒。蛋摇晃三次，裂纹逐渐透出暖光。1.98 秒时上半片蛋壳爆开，底壳随后碎裂。点击 Demo 的 **Egg Hatch**，或在 **Effect Library** 搜索同名特效。可分别调整蛋壳配色、**Glow Palette** 和 **Speckle Color**，并保存为变体。用 `PixelFxLayer.Middle` 绑定脚底，阴影、地面光和扬尘在角色身后，蛋壳、碎片和光线在身前。简化档保留摇晃、开裂、光束和大块蛋壳。孵化出的角色由游戏生成。[动图](docs/media/egg-hatch.gif) · [角色分层](docs/media/egg-hatch-layered.png) · [逐帧对照](docs/media/egg-hatch-comparison.png)

**Dissolve Burn（燃烧消散）** 从首帧接管角色显示。0.15 秒后脚底点火，火焰沿精灵轮廓向上蔓延，焦黑的像素化作余烬和灰烬，烟雾逐渐散去。整段持续 3.6 秒。点击 Demo 的 **Dissolve Burn**，或在 **Effect Library** 搜索同名特效。用 `PixelFxLayer.Middle` 绑定脚底，地面暖光和烟雾在身后，燃烧的身体、火苗和灰烬在身前。完整档可用 **Ash Palette** 调整灰烬配色，简化档保留燃烧边缘和火苗。角色需使用设置为 Simple 的 SpriteRenderer，纹理需开启 Read/Write。精灵缺失、不可读或超出画布时保留原角色显示。中断或播完时恢复显示状态，角色退场由游戏处理。[动图](docs/media/dissolve-burn.gif) · [角色分层](docs/media/dissolve-burn-layered.png) · [逐帧对照](docs/media/dissolve-burn-comparison.png)

**Disintegrate（角色瓦解）** 持续 3.4 秒。角色轮廓亮起，身体闪白，像素从头到脚逐渐剥离，随风飘散。点击 Demo 的 **Disintegrate**，或在 **Effect Library** 搜索同名特效。用 `PixelFxLayer.Middle` 绑定脚底，地面光环从角色前后穿过。完整档可用 **Wind Strength** 调整风力，用 **Accent Palette** 调整碎片配色。简化档保留描边、闪白、瓦解和光环。角色需使用可读取的 Simple SpriteRenderer 精灵，缺失、不可读或超出画布时保留原角色。特效停止或播完时恢复角色显示状态，实际移除角色由游戏处理。[动图](docs/media/disintegrate.gif) · [角色分层](docs/media/disintegrate-layered.png) · [逐帧对照](docs/media/disintegrate-comparison.png)

**Coin Drop（金币掉落）** 在 3 秒内抛出 7 枚旋转的金币。金币落地时弹起并闪光，停稳后依次消失。在 Demo 点击 **Coin Drop**，或在 **Effect Library** 搜索同名特效。用 **Coins** 调整数量（1–10 枚），用 **Smoke Palette** 单独调整烟雾配色，两者都能保存为变体。用 `PixelFxLayer.Middle` 绑定脚底，地面反光和扬尘在角色身后，金币和闪光在身前。简化档保留弹跳和闪光，省去烟雾、扬尘和星光粒子。掉落物的生成和拾取由游戏处理。[动图](docs/media/coin-drop.gif) · [角色分层](docs/media/coin-drop-layered.png) · [逐帧对照](docs/media/coin-drop-comparison.png)

**Void Orb（虚空法球）** 每 3.2 秒循环一次。三条旋臂围着黑色球心转动，七个光点在球边拉成弧线。每轮有两次吸收脉冲，球缘亮起时，球心仍保持暗色。在 Demo 点击 **Void Orb**，或在 **Effect Library** 搜索同名特效。用 `PixelFxLayer.Middle` 绑定脚底，漩涡和弧光在角色身后，法球和收缩光环在身前。简化档省去扬尘、微粒和流星。[动图](docs/media/void-orb.gif) · [角色分层](docs/media/void-orb-layered.png) · [逐帧对照](docs/media/void-orb-comparison.png)

**Soul Drain（灵魂汲取）** 每 3.2 秒循环一次。四个灵魂沿弯曲的光线加速飞入黑晶，每次吸收都会点亮晶体并激起一圈光环。在 Demo 点击 **Soul Drain**，或在 **Effect Library** 搜索同名特效。用 `PixelFxLayer.Middle` 绑定脚底，11 条汇聚线在角色身后，灵魂、拖尾与黑晶在身前。可用 **Soul Palette** 单独调整灵魂配色。种子控制雾点与流星，简化档省去雾点、流星和环绕粒子，保留灵魂轨迹和吸收闪光。[动图](docs/media/soul-drain.gif) · [角色分层](docs/media/soul-drain-layered.png) · [逐帧对照](docs/media/soul-drain-comparison.png)

**Shadow Tendrils（暗影触须）** 持续 3.2 秒。七条触须依次从墨池里弹起、弯卷，再缩回池中。墨滴落在池内激起涟漪，落在池外留下墨迹。在 Demo 点击 **Shadow Tendrils**，或在 **Effect Library** 搜索同名特效。用 `PixelFxLayer.Middle` 绑定脚底，墨池和后排四条触须在角色身后，前排三条触须和飞溅的墨滴在身前。种子控制触须形状和挥动节奏。简化档保留墨池、触须、流光和出入水闪光，省去烟雾、飞溅和装饰粒子。[动图](docs/media/shadow-tendrils.gif) · [角色分层](docs/media/shadow-tendrils-layered.png) · [逐帧对照](docs/media/shadow-tendrils-comparison.png)

**Shadow Flames（暗影火焰）** 每 2.4 秒循环一次。五束火舌从暗色火心向外渐变为紫色，浅色焰尖随风摇曳。在 Demo 点击 **Shadow Flames**，或在 **Effect Library** 搜索同名特效。用 `PixelFxLayer.Middle` 绑定脚底，焦痕、地面光晕和烟雾在角色身后，火焰与余烬在身前。种子控制烟雾、飘散的火苗和余烬。简化档省去这些粒子，保留四层火色和地面光晕。[动图](docs/media/shadow-flames.gif) · [角色分层](docs/media/shadow-flames-layered.png) · [逐帧对照](docs/media/shadow-flames-comparison.png)

**Necro Skulls（亡灵骷髅）** 每 3 秒绕行一圈。五颗骷髅拖着青烟绕过冷焰，移到近侧时眼窝亮起。在 Demo 点击 **Necro Skulls**，或在 **Effect Library** 搜索同名特效。用 `PixelFxLayer.Middle` 绑定脚底，远侧骷髅和地面光晕在角色身后，冷焰和近侧骷髅在身前。可分别调整火焰与骨色，种子控制上升的光点。简化档保留五颗骷髅、眼光和冷焰，省去烟尾与光点。[动图](docs/media/necro-skulls.gif) · [角色分层](docs/media/necro-skulls-layered.png) · [逐帧对照](docs/media/necro-skulls-comparison.png)

**Life Steal（生命汲取）** 持续 2.2 秒。目标受击后，七颗血球散开、悬停，再依次飞回施法者胸口，拖尾随之缩短。在 Demo 点击 **Life Steal** 可查看双角色演示，也可在 **Effect Library** 搜索同名特效。用 `PixelFxLayer.Middle` 绑定施法者脚底，命中点固定在右侧 104 像素、上方 24 像素处。让两个角色使用相同的排序层与顺序，伤口光晕和地面血迹就会在两人身后，血球在身前。施法者的精灵需开启 Read/Write 才能显示染色和描边。简化档保留血球、拖尾、闪光和染色，省去血滴、血迹、火星与余烬。[动图](docs/media/life-steal.gif) · [角色分层](docs/media/life-steal-layered.png) · [逐帧对照](docs/media/life-steal-comparison.png)

**Hex Sigil（诅咒法印）** 持续 4.2 秒。发光的笔尖沿外圈绕行，再一笔画出七芒星。七个符文依次亮起，法印在 2.6 秒时闪白，随后沿笔画碎裂。在 Demo 点击 **Hex Sigil**，或在 **Effect Library** 搜索同名特效。调整种子可改变符文的形状。用 `PixelFxLayer.Middle` 绑定脚底，烟雾和光晕在角色身后，法印与碎片在身前。简化档保留绘制过程、符文和爆闪，省去烟雾与碎片等粒子。[动图](docs/media/hex-sigil.gif) · [角色分层](docs/media/hex-sigil-layered.png) · [逐帧对照](docs/media/hex-sigil-comparison.png)

**Arrow Shot（射箭）** 默认在 0.56 秒放箭，0.8 秒抵达目标，下一帧出现命中火花。拉弓动作由游戏控制。用 `Draw Duration` 对齐角色松弦时刻，用 `Flight Speed` 调整飞行速度。预览时可改 `Target Distance` 或开启 `Secondary Target`。运行时传入 `LaunchPoint` 和 `LandingPoint`，飞行时间按两点距离计算。箭和火花分别显示在射手和目标前方。简化档保留箭体、反光和命中闪光，省去风线和碎屑。[动图](docs/media/arrow-shot.gif) · [逐帧对照](docs/media/arrow-shot-comparison.png)

**Dash Strike（冲刺斩）** 以冲刺前的脚底为原点，0.16 秒出刀，0.22 秒触发暴击。出刀位和目标位分别在前方 116 和 176 像素。用 `Radius (px)` 调整刀光半径，`Palette`、`Spark Palette` 和 `Impact Palette` 分别控制刀光、火星和暴击配色。运行时用 `Binding` 指定攻击者，用 `Hits[0].Binding` 指定目标的排序参照。两段特效一起显示在双方前面，位置由起点和方向确定。Demo 演示冲刺和回跳，项目中的角色动作由游戏控制。[动图](docs/media/dash-strike.gif) · [逐帧对照](docs/media/dash-strike-comparison.png)

**Earth Stomp（大地践踏）** 在 0.06 秒踏地，地面从目标脚下裂开，0.49 秒石刺命中。默认目标在施法者前方 112 像素。给 `Binding` 传入目标的 `Middle` 绑定，地裂、烟尘和后侧石刺会被角色遮挡，主石刺和碎石显示在身前。用 `follow: false` 固定在施放时的落点。`Spike Height (px)` 可调 24–80 像素，默认 62。`Palette` 和 `Glow Palette` 分别控制岩石和发光配色。简化档保留地裂、石刺和闪光，省去飞石、火星和烟尘。[分层动图](docs/media/earth-stomp.gif) · [逐帧对照](docs/media/earth-stomp-comparison.png)

**Ground Pound（腾空砸地）** 默认在 0.62 秒落地，冲击波向两侧展开。用 `Middle` 绑定落地角色，脚下的裂纹和尘环远弧会被角色挡住，近弧、碎石和闪光显示在身前。原地起跳时可在起跳前设置 `follow: false` 锁定落点。`Palette` 调整冲击配色，`Playback Speed` 控制整段 3.82 秒动作的节奏。Demo 演示起跳和两次受击反应，游戏负责角色动作和命中判定。[分层动图](docs/media/ground-pound.gif) · [逐帧对照](docs/media/ground-pound-comparison.png)

**Holy Smite（神圣惩击）** 先在目标脚下亮起金色标记，随后光柱落下，冲击波沿地面扩散。默认落点在施法者前方 118 像素。可用 `LandingPoint` 指定落点，或用 `Middle` 绑定目标，让角色挡住裂纹、烟尘和远侧波纹，近侧波纹与闪光显示在身前。Demo 在 0.47 秒演示施法和受击变色，2.3 秒恢复原色。游戏负责角色动作、染色和命中判定。[分层动图](docs/media/holy-smite.gif) · [逐帧对照](docs/media/holy-smite-comparison.png)

**Ice Lance Throw（冰枪投掷）** 在手边蓄力，投出带霜雾拖尾的冰枪，命中后雪花散开。默认蓄力 0.8 秒，飞行速度为每秒 12.5 个世界单位。`LaunchPoint` 和 `LandingPoint` 指定枪尖的起点和终点。飞行时间随距离变化，零距离会跳过飞行。三个阶段都在角色前方绘制。可分别调整蓄力配色、冰枪与雪花配色、枪身长度和雪花数量。`Secondary Target` 可预览半强度命中。角色动作、冰冻染色与伤害判定由游戏控制。[演示动图](docs/media/ice-lance-throw.gif) · [逐帧对照](docs/media/ice-lance-throw-comparison.png)

**Lightning Call（召雷）** 在目标脚下亮起法阵，随后三次落雷，地裂逐渐冷却。默认落点在施法者前方 130 像素。用 `LandingPoint` 指定落点，或用 `Middle` 绑定目标，让角色挡住远侧法阵和地裂，近侧法阵、雷光与火花显示在身前。`follow: false` 可以锁定施法时的落点。Demo 使用 0.72 倍缩放展示完整闪电，并演示三次受击及 2.5 秒时恢复原色。游戏负责角色动作、染色和判定。[分层动图](docs/media/lightning-call.gif) · [逐帧对照](docs/media/lightning-call-comparison.png)

**Meteor Call（陨石召唤）** 在施法者脚下展开法阵，1.43 秒时陨石开始下落，2.05 秒触发命中动作。默认落点在前方 170 像素，也可用 `LandingPoint` 指定。将施法者的 `CastBinding` 和目标的 `Binding` 都设为 `Middle`，法阵就能跟随施法者，冲击波则环绕目标。落点在施法开始时锁定，目标移动后陨坑留在原地。用 **Palette** 调整法阵，用 **Impact Palette** 调整陨石和爆炸。Demo 演示了目标受击变色和恢复。[分层动图](docs/media/meteor-call.gif) · [逐帧对照](docs/media/meteor-call-comparison.png)

**Pistol Shots（手枪三连射）** 在 0.14、0.42 和 0.70 秒开火，每发飞行 0.12 秒。播放开始时记录射手脚下的位置，目标默认在前方 180 像素。用 `Binding` 绑定射手，用 `Hits[0].Binding` 提供目标的排序信息。枪口火光、曳光和命中火花都显示在两人前方。目标移动时，弹道保持原定距离。**Palette** 控制枪口与曳光配色，**Impact Palette** 控制命中火花。Demo 演示后坐力和受击动作。[演示动图](docs/media/pistol-shots.gif) · [逐帧对照](docs/media/pistol-shots-comparison.png)

**Rocket Launcher（火箭筒）** 在 0.60 秒发射，火箭加速飞行 0.56 秒，1.16 秒触发爆炸。默认目标在前方 200 像素。用 `CastBinding` 绑定射手，`Binding` 以 `Middle` 绑定目标。整段动作根据播放开始时的目标脚底定位，目标移开后爆炸留在原地。发射火光和火箭显示在角色前方，目标挡住远侧冲击波，近侧冲击波盖住脚部。**Palette** 调整发射和尾焰配色，**Impact Palette** 调整爆炸配色。[分层动图](docs/media/rocket-launcher.gif) · [逐帧对照](docs/media/rocket-launcher-comparison.png)

**Sword Combo（剑术三连击）** 从攻击者起手时的脚下开始，依次播放单斩、交叉双斩和重劈，每次向前推进 10 像素，整段持续 2.975 秒。用 `Binding` 绑定攻击者，给 `Hits[0].Binding` 传入目标的 `Middle` 绑定。前两段剑光在两人身前，重劈时目标会挡住远侧冲击波。Demo 将目标放在前方 118 像素，演示迈步和受击反应。游戏负责角色动作和命中判定。可分别调整三段配色、首斩半径、重劈刀宽和火星密度。[分层动图](docs/media/sword-combo.gif) · [逐帧对照](docs/media/sword-combo-comparison.png)

**Zap Hit（电击命中）** 从左侧射入，在 0.05 秒时击中目标，留下逐渐冷却的分叉灼痕。用 `Direction` 调整入射方向。绑定角色时默认对齐目标中心。Demo 使用 **Upper**，灼痕覆盖角色。切换到 **Middle** 后，角色遮挡灼痕和烟雾，电弧、闪光和火星仍在身前。简化档省去烟雾和火星。默认速度下播放 0.9 秒。

**Heavy Landing（重落地）** 在角色脚下压出凹痕，碎石弹起再落地时扬起灰尘。使用 **Middle** 让两道尘环的远半圈从角色身后经过，近半圈遮住脚部。可用 **Stone Color** 调整石材颜色并保存变体。简化档保留凹痕、裂纹、尘环和闪光，三档都在 1.6 秒结束。角色的落地动作、顿帧和镜头震动由游戏控制。

**Impact Frame（打击闪帧）** 持续 0.3 秒。前两帧白底黑线，接着两帧反色，随后四帧线条向外退去，第九帧完全透明。用 **Burst Lines** 调整放射线数量（1–128，默认 64），两种颜色和线数都能保存到变体。使用 **Upper** 让闪帧盖在角色前方，默认中心对齐角色，也可指定命中锚点。320 × 180 的画布保持正向，取景和缩放由游戏控制。Full 与 Simplified 画面相同。

**Freeze（冰冻）** 从脚底开始，冰霜沿角色轮廓向上蔓延，冰块在 2.52 秒时碎裂，整个效果持续 4 秒。选择 **Middle** 可让地霜和冰雾位于角色身后，冰块和碎片位于身前。要显示贴身冰霜，请绑定使用 **Simple** 模式的 `SpriteRenderer`，并为精灵纹理或图集开启 **Read/Write**。无法读取遮罩时仍会显示地霜、冰块和碎裂。简化档保留主要冰片和解冻过程，省去装饰粒子。

</details>

在预览区用左键或中键拖动平移，滚轮缩放，右键或 Alt + 左键拖动旋转视角。**Ortho / Persp** 切换正交与透视，**Front** 恢复正视角，**Frame** 居中并适配角色和特效。

把 Hierarchy 里的角色或 Project 里的 Prefab 拖到 **Actor** 槽。预览场景使用角色副本，支持 SpriteRenderer、普通或蒙皮网格，以及通过项目已有 spine-unity 运行库加载的 Spine SkeletonRenderer。火球、射箭、冲刺斩、大地践踏、腾空砸地、神圣惩击、冰枪投掷、召雷、陨石召唤、手枪三连射、火箭筒和剑术三连击可以将角色设为 **Caster** 或 **Target**。角色以静态姿势显示，时间轴控制特效。Hit Flash 的轮廓着色使用可读的 SpriteRenderer，其他角色可以一起查看冲击火花和闪光。

在底部参数面板的 **Preview Transform** 调整特效的位置、旋转和各轴缩放。包内特效从场景零点开始，角色作为摆放参照。点 **Reset** 恢复零位置、零旋转和 `(1, 1, 1)` 缩放，点 **Frame** 可以把摆放后的特效和角色重新纳入画面。

勾选 **Include Transform in Variant** 后，点 **Save As Variant** 或 **Update Variant** 会把摆放写入同一个资产。重新选中变体会载入保存的摆放，`PixelFxPlayer.Play(variant, context)` 会在播放锚点按播放方向应用它。取消勾选并更新会清除资产中的摆放。火球的整条视觉路径以施法起点为基准变换，阶段时长沿用游戏传入的距离。Hit Flash 的描边和闪白贴住角色，冲击线和光效可独立摆放。

在预览播放条点击 **Copy for AI**，可复制当前特效 ID、资产路径、未保存的参数和预览设置。把复制的文本贴到 Codex，再说明想怎么改。

## 在代码中播放特效

内置特效、项目原创和变体都使用 `PixelFxVariant` 资产。选中卡片后点 **Ping Asset**，在 Project 窗口定位对应的 `.asset`，再拖到场景或 Prefab 的 Inspector 字段。本体读取 C# 定义的默认参数，变体读取保存的参数。添加 `PixelFxPlayer` 后，统一调用 `player.Play(effect, context)`。也可以按 ID 播放本体，例如 `player.Play("original/storm-pulse")`。

```csharp
using PixelFx;
using UnityEngine;

public sealed class FireballExample : MonoBehaviour
{
    [SerializeField] private PixelFxPlayer player;
    [SerializeField] private PixelFxVariant fireball;

    public void Cast(Vector3 muzzle, Vector3 target, Vector3 splash)
    {
        PixelFxPlayback playback = player.Play(fireball, new PixelFxContext
        {
            Position = transform.position,
            LaunchPoint = muzzle,
            LandingPoint = target,
            Hits = new[] { new PixelFxHit(target), new PixelFxHit(splash, 0.5f) }
        });
        playback.Completed += result => Debug.Log(result.WasStopped ? "Stopped" : "Finished");
    }
}
```

飞行速度以每特效秒移动的 Unity 单位数计。播放开始时会复制参数和目标位置。省略命中列表时，会在落点播放一次全强度爆炸。传入空列表可跳过爆炸。`PixelFxPlayer.DefaultQuality` 设置全局默认质量，`PixelFxContext.Quality` 可覆盖单次播放的质量。**Full** 绘制所有图层，**Simplified** 省略装饰粒子，**Off** 保留阶段时序与播放完成行为，同时跳过渲染资源分配。调用播放句柄的 `Stop()` 可中止播放。

### 角色分层播放

在 **Tools > PixelFX > Open Demo** 中进入 Play Mode，点击 **Layered Fireball**。施法环的远弧被 A 挡住，近弧盖住 A，爆炸跟随 B 的命中点并显示在 B 前面。

同一面板的 **Ground Slam** 在角色脚下播放冲击。使用 `new PixelFxActorBinding(actor, PixelFxLayer.Middle, follow: false)` 可在脚底固定落点，让地裂、尘柱和远弧在角色身后绘制，近弧和碎石在身前绘制。

点击同一面板的 **Divine Shield** 查看角色前后的护盾。它以脚底为锚点，可读精灵还能获得金色描边。

点击 **Hit Flash** 查看角色的白闪、红闪和描边。用 `new PixelFxActorBinding(actor, PixelFxLayer.Upper, chestAnchor)` 绑定受击者，可选的 `chestAnchor` 定位冲击线。轮廓贴合角色当前的精灵与尺寸，精灵纹理需启用 **Read/Write**。无可用遮罩时仍播放冲击火花和闪光。Effect Library 的 **Actor** 槽为空时，使用内置测试角色预览。

通过 `PixelFxActorBinding` 绑定一个角色的 `SpriteRenderer`。单段效果使用 `PixelFxContext.Binding`，施法使用 `CastBinding`，每次命中使用各自的 `PixelFxHit.Binding`。`Lower` 默认锚定脚底并在角色后方，`Middle` 默认锚定身体中心并使用效果提供的前后两道绘制，`Upper` 默认锚定头顶并在角色前方。锚点可通过 `Transform` 覆盖，例如把前景爆炸放在身体中心。位置默认跟随角色，设置 `follow: false` 可使用播放开始时的位置。详见[制作规范](docs/authoring.md#actor-relative-effect-layers)。

## 移植进度

以 `patch-gg/pixelfx@5294518` 为基准，21 个类别的 **244 / 244** 个上游特效均已通过仓库约定的移植验收。历史测试中的第 245 项是项目原创，单独计数。[查看逐项验收证据、画面差异与待复看事项](docs/migration.md#latest-checkpoint)。

- [x] 运行时播放、特效库预览、变体持久化和质量档
- [x] 移植 Heavy Cleave 并提供单段播放样例
- [x] 实现 Fireball Throw 的施法、按距离飞行与多目标命中
- [x] 复用上游蓄力、弹体和爆炸实现 Fireball Throw，并完成三阶段画面对照
- [x] 移植近战、命中和组合动作特效
- [x] 移植独立投射物特效
- [x] 移植元素和状态特效，再移植环境、生物和 UI 特效，以及奥术、暗影、科幻、生成、转场和拾取特效
- [x] 支持相对角色的下、中、上三层播放
- [x] 添加可复用的角色轮廓取样、着色和描边
- [ ] 添加可复用的动作时序

## 性能数据

**Effect Library** 在窗口打开时优先准备可见卡片。停止滚动 80 毫秒后分批补图，每次最多两张，4 毫秒为调度预算，单张复杂特效可能超时。最近 96 张缩略图缓存在内存中，磁盘缓存位于 `Library/PixelFX/Thumbnails/`。

| 首屏数据准备 | 优化前 | v1.0.0 |
| --- | ---: | ---: |
| Built-in，244 项首次打开 | 3,254 ms | 67 ms |
| Built-in，244 项再次打开 | 1,876 ms | 3.31 ms |
| All，1,000 项再次打开 | 7,564 ms | 2.71 ms |

Windows，Unity 2022.3.62f3 无图形编辑器，Ryzen 5 5600，16 GB 内存。测试工程包含 244 个官方效果和 756 个模拟变体。计时范围从创建窗口到发出首屏缩略图请求，未包含 IMGUI 绘制、角色渲染及异步加载。双列视口含预取共 16 张图，约 1.13 MiB 原始像素。再次打开时 16 张均命中磁盘缓存。

**运行时播放**

在 Windows 上使用 Unity 2022.3.62f3 无图形批处理模式测试 Heavy Cleave。下表为特效以 30 FPS 采样时，每次采样的平均 CPU 耗时。纹理提交列记录无图形设备时提交调用的 CPU 耗时。

| 质量档 | 实例数 | 模拟与光栅化 | 纹理提交 |
| --- | ---: | ---: | ---: |
| Full | 1 | 3.609 ms | 0.017 ms |
| Full | 10 | 34.530 ms | 0.159 ms |
| Full | 30 | 105.078 ms | 0.504 ms |
| Simplified | 1 | 2.854 ms | 0.012 ms |
| Simplified | 10 | 28.192 ms | 0.155 ms |
| Simplified | 30 | 80.382 ms | 0.422 ms |

初始化后的采样阶段，托管内存分配为 0 字节。可通过 **Tools > PixelFX > Measure Quality (1, 10, 30)** 复测。

## 制作规范与许可

项目原创在 `Assets/PixelFX/Originals/` 中维护。官方特效按 ID 存放在 `Packages/com.pixelfx.unity/Runtime/Effects/` 中。例如 `moves/fireball-throw` 对应 [Effects/moves/fireball-throw](Packages/com.pixelfx.unity/Runtime/Effects/moves/fireball-throw)。每个特效的绘制代码、粒子、专用阶段和辅助代码集中在自己的目录。共用的播放、变体和注册表位于 `Core/`，画笔和纹理处理位于 `Rendering/`。

运行时和编辑器代码采用 MIT 许可。包内的许可和署名文件记录了上游特效代码的归属。[特效制作规范](docs/authoring.md) · [Codex 技能](skills/pixelfx-unity/SKILL.md)

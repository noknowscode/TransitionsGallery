# Transitions.dev → WinUI 3 / XAML Reference

A complete teardown of every transition showcased on **https://transitions.dev/**, mapped to native **WinUI 3 (Windows App SDK)** animation APIs.

Every timing, easing curve, distance, blur, and scale value below was extracted from the site's actual inlined source (the React snippets, the paired CSS, and the shared motion-token files), not inferred. Where the site uses canvas/`requestAnimationFrame` and does not inline copyable code (confetti, card stack, organic shimmer, image tilt, and the two Pro items), the entry is reconstructed from observed behavior and labelled as such.

---

## How to read this

Each transition entry has a fixed shape:

- **What happens** — step-by-step visual description.
- **Motion breakdown** — translation, scale, rotation, opacity, blur, clip, transform-origin, easing, duration, delay, stagger, overshoot.
- **WinUI mapping** — the closest native implementation, with code.
- **Notes / differences** — where WinUI can't match 1:1 and the closest approximation.

The single most reusable takeaway is in **Part 1**: the whole site is built on one small motion-token scale. Port those tokens once as WinUI resources and ~80% of these transitions become parameter changes rather than bespoke work.

---

## Part 1 — The shared motion system (port this first)

The site drives nearly everything from five token files. Resolved values:

### Duration (ms)

| Token | ms | Used by |
|---|---|---|
| `stagger` | 40 | per-item stagger offset |
| `micro` | 80 | tooltip delay, shake segment |
| `quick` | 150 | modal/dropdown **close**, text swap, tooltip in |
| `fast` | 250 | icon swap, dropdown/modal **open**, tabs, page slide |
| `medium` | 350 | panel close |
| `slow` | 400 | panel open, skeleton reveal |
| `verySlow` | 500 | emphasis, badge appear, text reveal |

Note the asymmetry convention throughout: **open is slower than close** (fast 250 in / quick 150 out). Reproduce this in WinUI by giving your open and close storyboards different `Duration`s.

### Easing → WinUI `KeySpline`

CSS `cubic-bezier(x1,y1,x2,y2)` maps **exactly** to a XAML `SplineDoubleKeyFrame`'s `KeySpline` with `ControlPoint1="x1,y1"` and `ControlPoint2="x2,y2"`. This is the cleanest bridge in the whole document — prefer it over trying to match a built-in `EasingFunction`.

| Token | cubic-bezier | KeySpline CP1 / CP2 | Nearest built-in |
|---|---|---|---|
| `smoothOut` | `0.22, 1, 0.36, 1` | `0.22,1` / `0.36,1` | `ExponentialEase` EaseOut (≈exp 5) |
| `inOut` (ease-in-out) | `0.42, 0, 0.58, 1` | `0.42,0` / `0.58,1` | `SineEase` EaseInOut |
| `out` (ease-out) | `0, 0, 0.58, 1` | `0,0` / `0.58,1` | `QuadraticEase` EaseOut |
| `linear` | — | linear key frame | `LinearDoubleKeyFrame` |
| `bounce` | `0.34, 1.36, 0.64, 1` | `0.34,1.36` / `0.64,1` | `BackEase` EaseOut, small amp |
| `bounceStrong` | `0.34, 3.85, 0.64, 1` | `0.34,3.85` / `0.64,1` | **Spring** (see below) |

A `KeySpline` whose control-point Y exceeds 1 (the two bounce curves) produces genuine **overshoot**: the animated value sails past its target and settles back. That is how the site gets its springy accents without a physics engine, and it ports verbatim to WinUI.

For the strong overshoot cases (`bounceStrong`, avatar return, toggle bounce, card-stack fan) WinUI has a better-than-CSS answer: **Composition natural-motion springs** — `SpringVector3NaturalMotionAnimation` / `SpringScalarNaturalMotionAnimation`. Springs are frame-rate-independent, run off the UI thread, and model damping directly.

```csharp
// Reusable overshoot spring (approximates bounceStrong on a scalar)
var spring = compositor.CreateSpringScalarAnimation();
spring.DampingRatio = 0.45f;      // <1 = overshoot; lower = bouncier
spring.Period = TimeSpan.FromMilliseconds(40);
spring.FinalValue = 1.0f;
visual.StartAnimation("Scale.X", spring);
```

Per-transition curves that appear beyond the shared six (all `0.34,*,0.64,1` "back-out" family unless noted):

| Where | cubic-bezier |
|---|---|
| Number pop-in (p9) | `0.34, 1.45, 0.64, 1` |
| Success bob (p10) | `0.34, 1.35, 0.64, 1` |
| Dropdown-morph open (p20) | `0.34, 1.25, 0.64, 1` |
| Like pop (p23) | `0.34, 1.96, 0.64, 1` |
| Toggle (p27) | `0.34, 1.35, 0.64, 1` |
| Counter reel (p26) | `0.16, 1, 0.3, 1` (expo-out) |
| Badge close (p1) | `0.4, 0, 0.2, 1` (Material standard) |

### Distance (px) — keep travel small

| Token | px | Used by |
|---|---|---|
| `micro` | 4 | text swap |
| `small` | 6 | error shake (small segment) |
| `base` | 8 | badge diagonal, page slide, shake (large) |
| `medium` | 12 | text reveal |
| `large` | 30 | check badge appear |

WinUI uses **device-independent pixels** too, so these values transfer unchanged to `Translation`/`Offset`.

### Blur (px) — motion blur, cleared to 0 at rest

| Token | px | Used by |
|---|---|---|
| `small` | 2 | panel, icon swap, text swap, skeleton, number pop-in |
| `medium` | 3 | page slide, text reveal |
| `large` | 8 | success check open |

**This is the biggest platform gap.** XAML has no animatable blur. You need the **Composition + Win2D** path: a `CompositionEffectBrush` wrapping `Microsoft.Graphics.Canvas.Effects.GaussianBlurEffect`, with `BlurAmount` marked animatable and driven by a `ScalarKeyFrameAnimation`. Reusable helper is in Part 2.

### Scale — surfaces grow in from just under 1

| Token | value | Used by |
|---|---|---|
| `large` | 0.96 | modal open/close |
| `medium` | 0.97 | dropdown open |
| `small` | 0.98 | tooltip open |
| `tiny` | 0.99 | dropdown close |

Maps to Composition `Visual.Scale` (Vector3) or XAML `ScaleTransform`. Always pair with a matching `CenterPoint`/`RenderTransformOrigin` (see transform-origin notes per entry).

---

## Part 2 — WinUI technique primer (which API for which job)

| Web construct | WinUI primary | WinUI fallback |
|---|---|---|
| CSS `transition` on class/state toggle | **Composition Implicit Animations** (`ImplicitAnimationCollection`) | `VisualStateManager` + `Storyboard` |
| CSS `@keyframes` (multi-stop) | `Storyboard` w/ `*UsingKeyFrames` + `SplineDoubleKeyFrame` | Composition `KeyFrameAnimation` |
| `cubic-bezier()` | `KeySpline` on a spline key frame | `EasingFunctionBase` subclass |
| `transform: translate/scale/rotate` | Composition `Offset` / `Scale` / `RotationAngleInDegrees` | XAML `CompositeTransform` |
| `filter: blur()` | Composition + **Win2D** `GaussianBlurEffect` | (none in pure XAML) |
| `opacity` | `Visual.Opacity` or `UIElement.Opacity` | Storyboard `DoubleAnimation` |
| `transform-origin` | `Visual.CenterPoint` | `RenderTransformOrigin` |
| `clip-path` / `overflow:hidden` reveal | `Visual.Clip` (`InsetClip`, animatable) | `Grid` clip geometry |
| gradient mask (shimmer) | `CompositionLinearGradientBrush` + `CompositionMaskBrush`, animate `Offset` | Win2D |
| spring / overshoot | `SpringScalar/Vector3NaturalMotionAnimation` | `KeySpline` with Y>1 |
| page / shared-element | **`ConnectedAnimationService`** | `Storyboard` |
| built-in enter/exit | `ThemeTransition`s (`EntranceThemeTransition`, `PopupThemeTransition`, `RepositionThemeTransition`) | — |
| SVG stroke draw | `Path.StrokeDashOffset` animation | Lottie via `AnimatedVisualPlayer` |
| 3D pointer tilt | `PlaneProjection` (RotationX/Y, built-in perspective) | Composition `RotationAxis` + perspective matrix |
| particle burst | Composition child visuals + spring/keyframe offsets | Win2D |

### Reusable helper — animatable Composition blur

```csharp
using Microsoft.Graphics.Canvas.Effects;   // Win2D (Microsoft.Graphics.Win2D)
using Microsoft.UI.Composition;
using Microsoft.UI.Xaml.Hosting;

static SpriteVisual AttachBlur(UIElement host, Compositor c, float radius)
{
    var effect = new GaussianBlurEffect
    {
        Name = "blur",
        BlurAmount = radius,
        Source = new CompositionEffectSourceParameter("src")
    };
    var factory = c.CreateEffectFactory(effect, new[] { "blur.BlurAmount" });
    var brush = factory.CreateBrush();
    brush.SetSourceParameter("src", c.CreateBackdropBrush()); // or a surface brush of the element
    var sprite = c.CreateSpriteVisual();
    sprite.Brush = brush;
    ElementCompositionPreview.SetElementChildVisual(host, sprite);
    return sprite;
}

// Animate BlurAmount 2 -> 0 with smoothOut over 250ms
static void AnimateBlurOut(SpriteVisual sprite, Compositor c)
{
    var a = c.CreateScalarKeyFrameAnimation();
    a.InsertKeyFrame(0f, 2f);
    a.InsertKeyFrame(1f, 0f, c.CreateCubicBezierEasingFunction(
        new Vector2(0.22f, 1f), new Vector2(0.36f, 1f)));   // smoothOut
    a.Duration = TimeSpan.FromMilliseconds(250);
    sprite.Brush.Properties.StartAnimation("blur.BlurAmount", a);
}
```

### Reusable helper — implicit animation (the CSS-`transition` analogue)

```csharp
var visual = ElementCompositionPreview.GetElementVisual(element);
var implicit_ = compositor.CreateImplicitAnimationCollection();

var offsetAnim = compositor.CreateVector3KeyFrameAnimation();
offsetAnim.Target = "Offset";
offsetAnim.InsertExpressionKeyFrame(1f, "this.FinalValue",
    compositor.CreateCubicBezierEasingFunction(new(0.22f,1f), new(0.36f,1f)));
offsetAnim.Duration = TimeSpan.FromMilliseconds(250);
implicit_["Offset"] = offsetAnim;
visual.ImplicitAnimations = implicit_;   // now any Offset change tweens automatically
```

Everything below leans on these two helpers plus the `KeySpline` table above.

---

## Part 3 — Catalog (grouped)

**Element entrance / exit — surfaces**
1. Modal open/close · 2. Menu dropdown · 3. Panel reveal · 4. Toast open/close · 5. Tooltip · 6. Dropdown menu morph

**Layout / resize**
7. Card resize · 8. Accordion

**Page / shared element**
9. Page side-by-side

**Text motion**
10. Text states swap · 11. Texts reveal · 12. Number pop-in · 13. Spinning counter · 14. Shimmer text · 15. Organic shimmer\*

**Feedback / status**
16. Notification badge · 17. Success check · 18. Error state shake · 19. Skeleton loader & reveal · 20. Like button · 21. Checkbox check · 22. Icon swap

**Navigation**
23. Tabs sliding · 24. Learn more hover

**Input**
25. Input clear with dissolve · 26. Toggle

**Hover / pointer 3D**
27. Avatar group hover · 28. Card stack hover\* · 29. 3D tilt · 30. Image open tilt\*

**Pro**
31. Pro gradient text\* · 32. Delete with smoky dissolve\*

\* = canvas / per-frame JS / Pro; reconstructed from behavior, not inlined source.

---

## Part 4 — Per-transition entries

---

### 1. Modal open/close  *(surface entrance/exit)*

**What happens.** A dialog fades and scales up from 0.96 to 1 behind a backdrop that fades in. Close reverses on a faster clock. Open 250ms, close 150ms.

**Motion breakdown.**
- Scale: 0.96 → 1 (open), 1 → 0.96 (close). Origin: center.
- Opacity: 0 → 1 dialog + backdrop.
- Easing: `smoothOut` (0.22,1,0.36,1) both directions.
- Duration: open `fast` 250ms; close `quick` 150ms. No translation, blur, or rotation.

**WinUI mapping.** `ContentDialog` already ships this exact feel, but to match values use a Composition scale+opacity pair, or `PopupThemeTransition`.

```xml
<Grid x:Name="Dialog" Opacity="0">
  <Grid.Resources>
    <Storyboard x:Key="Open">
      <DoubleAnimation Storyboard.TargetName="Dialog" Storyboard.TargetProperty="Opacity"
                       To="1" Duration="0:0:0.25"/>
      <DoubleAnimationUsingKeyFrames Storyboard.TargetName="DlgScale" Storyboard.TargetProperty="ScaleX">
        <SplineDoubleKeyFrame KeyTime="0:0:0.25" Value="1" KeySpline="0.22,1 0.36,1"/>
      </DoubleAnimationUsingKeyFrames>
      <DoubleAnimationUsingKeyFrames Storyboard.TargetName="DlgScale" Storyboard.TargetProperty="ScaleY">
        <SplineDoubleKeyFrame KeyTime="0:0:0.25" Value="1" KeySpline="0.22,1 0.36,1"/>
      </DoubleAnimationUsingKeyFrames>
    </Storyboard>
  </Grid.Resources>
  <Grid.RenderTransform>
    <ScaleTransform x:Name="DlgScale" ScaleX="0.96" ScaleY="0.96"/>
  </Grid.RenderTransform>
  <Grid.RenderTransformOrigin>0.5,0.5</Grid.RenderTransformOrigin>
</Grid>
```

**Notes.** 1:1 achievable. Prefer Composition (`Visual.Scale`/`CenterPoint`) so it runs off-thread. Give the close Storyboard `Duration="0:0:0.15"` to preserve the open/close asymmetry.

---

### 2. Menu dropdown  *(origin-aware surface)*

**What happens.** A menu grows from its trigger corner: pre-scale 0.97 → 1, opacity 0 → 1, `transform-origin: top right`. Close scales to 0.99 (`tiny`) and fades, faster.

**Motion breakdown.**
- Scale: 0.97 → 1 open; 1 → 0.99 close. **Origin: top-right** (origin-aware — the surface appears anchored to the button).
- Opacity: 0 → 1.
- Easing `smoothOut`; open `fast` 250ms, close `quick` 150ms.

**WinUI mapping.** Set `CenterPoint` to the anchored corner so the grow is directional.

```csharp
var v = ElementCompositionPreview.GetElementVisual(menu);
v.Size = menu.RenderSize.ToVector2();
v.CenterPoint = new Vector3(v.Size.X, 0, 0);   // top-right origin
var scale = compositor.CreateVector3KeyFrameAnimation();
scale.InsertKeyFrame(0f, new Vector3(0.97f,0.97f,1));
scale.InsertKeyFrame(1f, Vector3.One,
    compositor.CreateCubicBezierEasingFunction(new(0.22f,1f), new(0.36f,1f)));
scale.Duration = TimeSpan.FromMilliseconds(250);
v.StartAnimation("Scale", scale);
```

**Notes.** `MenuFlyout` gets close automatically. The one thing to add is the origin-aware `CenterPoint`; the default flyout transition scales from a fixed point.

---

### 3. Panel reveal  *(surface + blur + lift)*

**What happens.** A panel rises ~28px, unblurs (2px → 0), and fades in. Open is slow and smooth; close is medium.

**Motion breakdown.**
- Translation: `translateY(-28px)` settle (rises into place).
- Blur: 2px → 0 (`blur.small`).
- Opacity: 0 → 1.
- Easing `smoothOut`; open `slow` 400ms, close `medium` 350ms.
- Clip: content sits under a clip pad (54px top / 14px sides) so it reveals rather than overflows.

**WinUI mapping.** Composition `Offset.Y` + animatable blur (Part 2 helper) + `Visual.Clip = InsetClip` to mask travel.

```csharp
var v = ElementCompositionPreview.GetElementVisual(panel);
v.Clip = compositor.CreateInsetClip();           // masks the rise
var y = compositor.CreateScalarKeyFrameAnimation();
y.InsertKeyFrame(0f, 28f);
y.InsertKeyFrame(1f, 0f, compositor.CreateCubicBezierEasingFunction(new(0.22f,1f), new(0.36f,1f)));
y.Duration = TimeSpan.FromMilliseconds(400);
v.StartAnimation("Offset.Y", y);
// pair with opacity 0->1 (400ms) and blur 2->0 via AnimateBlurOut
```

**Notes.** The blur requires Win2D. Everything else is exact.

---

### 4. Toast open/close  *(surface, asymmetric clock)*

**What happens.** A pill rises 16px from below, scales 0.97 → 1, unblurs 2px → 0, fades in. Open 350ms; the resting/close transition uses 250ms, so toggling gives open/close asymmetry "for free."

**Motion breakdown.**
- Translation: `translateY(16px)` → 0.
- Scale 0.97 → 1; Opacity 0 → 1; Blur 2 → 0.
- Easing `smoothOut`; open `slow`-ish 350ms, close 250ms.

**WinUI mapping.** Same recipe as Panel reveal with distance 16 and scale 0.97; or lean on `EntranceThemeTransition` for a quick approximation.

**Notes.** Encode asymmetry via two durations. Composition offset+scale+opacity + Win2D blur = exact.

---

### 5. Tooltip  *(delayed-in, instant-out)*

**What happens.** Tooltip scales from 0.98, fades in after an 80ms delay; on leave it fades out almost instantly (50ms, no delay).

**Motion breakdown.**
- Scale 0.98 → 1; Opacity 0 → 1.
- Easing `ease-out`. In: 150ms after **80ms delay**. Out: **50ms, no delay** (the asymmetry is the whole point — appear-only delay).

**WinUI mapping.** `ToolTip` has open/close behavior; to match, use a Composition scale+opacity with `DelayTime` on the in-animation and a near-zero out.

```csharp
var inAnim = compositor.CreateScalarKeyFrameAnimation();
inAnim.Target = "Opacity";
inAnim.DelayTime = TimeSpan.FromMilliseconds(80);
inAnim.InsertKeyFrame(1f, 1f, compositor.CreateCubicBezierEasingFunction(new(0f,0f), new(0.58f,1f)));
inAnim.Duration = TimeSpan.FromMilliseconds(150);
```

**Notes.** Exact. Key detail people miss: the delay belongs to **enter only**.

---

### 6. Dropdown menu morph  *(button → surface)*

**What happens.** A 40×40 plus-button morphs into a 183×172 menu: width/height/radius tween; the plus icon slides out (−40px), blurs, scales, and rotates 45° while the menu content slides in and unblurs. Close plays a 700ms "anticipation" wobble (translate out 5px then back).

**Motion breakdown.**
- Size: 40×40 → 183×172; radius 40 → 20.
- Plus icon: opacity 1→0, `translateX(-40px)`, blur 0→2, `scale(0.97) rotate(45deg)`.
- Menu content: opacity 0→1, `translateX(40→0)`, blur 2→0.
- Easing: open size `0.34,1.25,0.64,1` (gentle back-out); slides/fades `smoothOut`; close anticipation `smoothOut` over 700ms.
- Durations: open 350ms; fades 200ms; close 250ms + 700ms anticipation.

**WinUI mapping.** Animate `Width`/`Height`/`CornerRadius` (Storyboard) plus a Composition cross-fade of two child layers. Radius animation needs `CornerRadius` via a Storyboard `ObjectAnimationUsingKeyFrames` or code-driven interpolation (CornerRadius isn't a `double`).

```csharp
// Size morph
var open = new Storyboard();
foreach (var (prop, to) in new[] { ("Width",183d), ("Height",172d) }) {
    var a = new DoubleAnimation { To = to, Duration = TimeSpan.FromMilliseconds(350),
        EasingFunction = new BackEase{ EasingMode=EasingMode.EaseOut, Amplitude=0.25 } };
    Storyboard.SetTarget(a, morphRoot); Storyboard.SetTargetProperty(a, prop);
    open.Children.Add(a);
}
```

**Notes.** WinUI can't tween `CornerRadius` on a Storyboard directly; interpolate it in a `CompositionScopedBatch` or a `rendering` tick. The rotate/blur/scale of the plus is standard. Close anticipation = a small Composition offset keyframe (0 → 5 → 0).

---

### 7. Card resize  *(layout)*

**What happens.** A card smoothly tweens its width and height between two sizes (300ms), content reflowing.

**Motion breakdown.** Width + height interpolate; easing `smoothOut`; duration 300ms. No opacity/scale — a true layout size tween.

**WinUI mapping.** Two options. (a) If size is explicit, Storyboard `Width`/`Height`. (b) For content-driven size, use Composition **implicit animation on `Size`** so any relayout tweens:

```csharp
var v = ElementCompositionPreview.GetElementVisual(card);
var sizeAnim = compositor.CreateVector2KeyFrameAnimation();
sizeAnim.Target = "Size";
sizeAnim.InsertExpressionKeyFrame(1f, "this.FinalValue",
    compositor.CreateCubicBezierEasingFunction(new(0.22f,1f), new(0.36f,1f)));
sizeAnim.Duration = TimeSpan.FromMilliseconds(300);
v.ImplicitAnimations = compositor.CreateImplicitAnimationCollection();
v.ImplicitAnimations["Size"] = sizeAnim;
```

**Notes.** Animating layout `Width/Height` invalidates layout each frame (fine for one card). Composition `Size` implicit animation is smoother but doesn't reflow children mid-tween — set a clip if content should crop.

---

### 8. Accordion  *(layout, grid-rows trick)*

**What happens.** A panel expands/collapses its height while a chevron flips (`scaleY(-1)`); inner content unblurs and fades as it opens. 250ms.

**Motion breakdown.**
- Height: 0 → content, via CSS `grid-template-rows: 0fr → 1fr` (no JS measuring).
- Chevron: `scaleY(-1)` flip, 250ms.
- Inner: opacity 0→1, blur small→0.
- Easing `smoothOut`; 250ms.

**WinUI mapping.** WinUI has **no `Auto`-height animation** and no `fr`-tween equivalent, so you must measure. Measure content, animate `Height` 0 → measured with a `SplineDoubleKeyFrame`, then set back to `Auto` on completion. Chevron flip = `ScaleTransform.ScaleY 1 → -1`.

```csharp
content.Measure(new Size(content.ActualWidth, double.PositiveInfinity));
double target = content.DesiredSize.Height;
var a = new DoubleAnimationUsingKeyFrames();
a.KeyFrames.Add(new SplineDoubleKeyFrame{ KeyTime=TimeSpan.FromMilliseconds(250),
    Value=target, KeySpline=new KeySpline{ControlPoint1=new(0.22,1),ControlPoint2=new(0.36,1)}});
```

**Notes.** This is the clearest "web is easier" case. The measure-then-animate dance is required; `Expander` gives a built-in (non-matching) approximation.

---

### 9. Page side-by-side  *(page / shared element)*

**What happens.** Forward/back page transition: outgoing page slides out and blurs, incoming slides in from ±8px, unblurs, fades. Direction depends on nav direction. 250ms.

**Motion breakdown.**
- Translation: `translateX(±8px)` → 0 (small, "settle" not "fly").
- Blur: 3px → 0 (`medium`); Opacity 0 → 1.
- Easing `smoothOut`; slide + fade 250ms.

**WinUI mapping.** Two native routes: (a) `Frame.Navigate` with `SlideNavigationTransitionInfo` (has `FromLeft`/`FromRight`), the idiomatic answer; (b) hand-rolled Composition offset+opacity+blur for exact 8px/3px values.

```csharp
Frame.Navigate(typeof(NextPage), null,
    new SlideNavigationTransitionInfo { Effect = SlideNavigationTransitionEffect.FromRight });
```

**Notes.** Built-in slide travels farther than 8px; for the subtle settle, disable it and drive Composition offsets (8px) plus Win2D blur.

---

### 10. Text states swap  *(text)*

**What happens.** One status string leaves (drops 4px + blurs), the text swaps, the new string enters from below (rises 4px, unblurs). 150ms per phase.

**Motion breakdown.**
- Translation `translateY(4px)` (`micro`); Blur small; Opacity.
- Three-phase JS: exit old → swap text → enter new. Easing `ease-in-out`, `quick` 150ms.

**WinUI mapping.** Two `TextBlock`s cross-faded, or one whose text changes between an out and in Composition animation chained via `CompositionScopedBatch.Completed`.

```csharp
var batch = compositor.CreateScopedBatch(CompositionBatchTypes.Animation);
// animate out: Offset.Y 0->4, Opacity 1->0, blur 0->2 (150ms, ease-in-out)
batch.End();
batch.Completed += (_,__) => { text.Text = next; /* animate in: 4->0, 0->1, 2->0 */ };
```

**Notes.** Exact except blur (Win2D). The reflow trick becomes "swap text inside the batch-completed handler."

---

### 11. Texts reveal  *(text, staggered entrance)*

**What happens.** Two lines rise 12px, unblur (5px → 0... token says medium 3, CSS override 5px), and fade, with a 40ms stagger between lines. 500ms.

**Motion breakdown.**
- Translation 12px → 0 (`medium`); Blur ~3–5px → 0; Opacity 0→1.
- Stagger 40ms per line. Easing `smoothOut`; `verySlow` 500ms.

**WinUI mapping.** Composition entrance per line with `DelayTime = index * 40ms`. Or `ItemsRepeater` + implicit show animation.

```csharp
for (int i=0;i<lines.Count;i++){
   var y = compositor.CreateScalarKeyFrameAnimation();
   y.DelayTime = TimeSpan.FromMilliseconds(40*i);
   y.InsertKeyFrame(0f,12f); y.InsertKeyFrame(1f,0f, smoothOut);
   y.Duration = TimeSpan.FromMilliseconds(500);
   ElementCompositionPreview.GetElementVisual(lines[i]).StartAnimation("Offset.Y", y);
}
```

**Notes.** Exact except blur.

---

### 12. Number pop-in  *(text, per-digit)*

**What happens.** Digits fly in from below (8px), unblur (3.5px), fade, scaling up with a springy back-out; each digit staggered 70ms.

**Motion breakdown.**
- Translation `translate(distance * dir)` — dir (0,1) so straight up 8px.
- Blur 3.5px → 0; Opacity 0→1.
- Easing `0.34,1.45,0.64,1` (back-out overshoot); duration `verySlow` 500ms; stagger 70ms per digit.

**WinUI mapping.** Per-digit `TextBlock`, Composition offset+opacity+scale with the back-out cubic-bezier and `DelayTime = 70ms * index`. Overshoot via the Y>1 curve or a spring.

**Notes.** Exact minus blur. The (dir-x,dir-y) vector lets you re-aim the fly-in; expose it as a Vector2 param.

---

### 13. Spinning counter  *(text, reel)*

**What happens.** Each digit is a clipped vertical reel of 0–9 cells (30px each). On animate, the strip translates up `(spins*10 + digit)` cells — 3 full spins then lands — with vertical motion blur and a 90ms per-column left-to-right cascade. 1400ms, expo-out.

**Motion breakdown.**
- Translation: `translateY(-(30 * (3*10 + digit))px)`.
- Motion blur ~3px during spin (SVG blur driver).
- Easing `0.16,1,0.3,1` (expo-out); 1400ms; column stagger 90ms.

**WinUI mapping.** Per digit, a `Canvas`/`StackPanel` strip of `TextBlock`s inside a clipped host; animate the strip's `Offset.Y` with the expo-out curve and per-column `DelayTime`. Motion blur via Win2D directional blur (or skip).

```csharp
double y = -(30 * (3*10 + digit));
var a = compositor.CreateScalarKeyFrameAnimation();
a.DelayTime = TimeSpan.FromMilliseconds(90*col);
a.InsertKeyFrame(1f, (float)y, compositor.CreateCubicBezierEasingFunction(new(0.16f,1f), new(0.3f,1f)));
a.Duration = TimeSpan.FromMilliseconds(1400);
stripVisual.StartAnimation("Offset.Y", a);
```

**Notes.** Reel + expo-out is exact. Directional motion blur is the only gap; Win2D `DirectionalBlurEffect` approximates it.

---

### 14. Shimmer text  *(text, masked gradient)*

**What happens.** A moving highlight sweeps across muted text — a gradient band (400% wide) whose `background-position` animates 100% → 0% on loop. 2000ms linear.

**Motion breakdown.** Background-position sweep; no transform. Easing `linear`; 2000ms; infinite.

**WinUI mapping.** `CompositionLinearGradientBrush` used as a **text mask** via `CompositionMaskBrush`, animating the gradient `Offset` on a looping animation. Getting the brush to clip to glyphs needs the text rendered to a `CompositionSurface` (Win2D `CanvasTextLayout`) used as the mask's `Mask`.

```csharp
var grad = compositor.CreateLinearGradientBrush();
// stops: muted, highlight, muted; animate grad.Offset.X from +w to 0, 2000ms linear, iteration Forever
```

**Notes.** Achievable but heavier than CSS — text-as-mask is the friction. A simpler approximation: a highlight `SpriteVisual` sweeping under a text-shaped opacity mask.

---

### 15. Organic shimmer  *(text, canvas)*  — *reconstructed*

**What happens.** A wavy, phase-locked shimmer with an edge glow that ripples across the surface — richer than the linear sweep, with multiple gradient layers whose positions cycle through a 4-keyframe wave (see `pv1v`), plus a hue-rotate.

**Motion breakdown.** Multi-stop background-position wave (4 phases), continuous; edge glow phase-locked to the wave; hue-rotate loop. Not a copyable inline snippet on the free tier.

**WinUI mapping.** Composition with several layered `CompositionLinearGradientBrush`es whose `Offset`/`AnchorPoint` animate on offset phases, combined via `CompositionEffectBrush` (Win2D blend), with a `HueRotationEffect` animated for the color cycle.

**Notes.** Fully doable in Composition + Win2D but bespoke; budget real effort. No 1:1 shortcut.

---

### 16. Notification badge  *(feedback, spring pop)*

**What happens.** A badge slides in diagonally from `(-8.2px, 12.4px)` and pops with a bounce; opacity ramps over 400ms while the position settles in 260ms with a bounce curve.

**Motion breakdown.**
- Translation: `translate(-8.2px, 12.4px)` → 0.
- Scale pop with `ease-bounce` (0.34,1.36,0.64,1).
- Opacity 0→1 over 400ms; position 260ms; close 180ms with Material `0.4,0,0.2,1`.

**WinUI mapping.** Composition offset (diagonal) + a **spring scale** for the pop; opacity 400ms.

```csharp
var pop = compositor.CreateSpringScalarAnimation();
pop.DampingRatio = 0.6f; pop.FinalValue = 1f;
badgeVisual.Scale = new Vector3(0.6f);
badgeVisual.StartAnimation("Scale.X", pop);
badgeVisual.StartAnimation("Scale.Y", pop);
```

**Notes.** Exact; spring is a better match than the CSS bounce curve.

---

### 17. Success check  *(feedback, multi-track)*

**What happens.** A check badge fades in, rotates from 80° to 0, unblurs from 10px, bobs down 40px → 0 with a back-out, and the SVG checkmark path draws itself (stroke) after an 80ms delay. All ~500ms.

**Motion breakdown.**
- Opacity 0→1 (`smoothOut`, 500ms).
- Rotation 80° → 0 (`smoothOut`).
- Blur 10px → 0 (`large`+; 500ms).
- Bob: `translateY(40px)` → 0, ease `0.34,1.35,0.64,1` (back-out).
- Path draw: `stroke-dashoffset` → 0, 500ms, `smoothOut`, delay 80ms.

**WinUI mapping.** Composition for opacity/rotation/blur/offset (parallel), and a XAML `Path` with animated `StrokeDashOffset` for the draw.

```xml
<Path x:Name="Check" Stroke="{ThemeResource SystemAccentColor}" StrokeThickness="1.5"
      Data="M4,8 L7,11 L12,5" StrokeDashArray="20" StrokeDashOffset="20"/>
```
```csharp
var draw = new DoubleAnimation{ To=0, BeginTime=TimeSpan.FromMilliseconds(80),
   Duration=TimeSpan.FromMilliseconds(500),
   EasingFunction=new ExponentialEase{EasingMode=EasingMode.EaseOut, Exponent=5}};
Storyboard.SetTarget(draw, Check); Storyboard.SetTargetProperty(draw,"StrokeDashOffset");
```

**Notes.** Rotation/bob/fade exact; blur via Win2D; stroke draw exact with `StrokeDashArray`≈path length.

---

### 18. Error state shake  *(feedback)*

**What happens.** On error the field shakes horizontally: 0 → +6 → −6 → +4 (overshoot) → 0, with red border/text, then reverts after a 3s hold.

**Motion breakdown.**
- Translation X keyframes at 28.57% / 57.14% / 78.57% (`distance-small` 6px, overshoot 4px).
- Easing `smoothOut` between segments; segment ~80/60ms; revert 280ms after 3000ms hold.

**WinUI mapping.** Storyboard `DoubleAnimationUsingKeyFrames` on `TranslateTransform.X` with spline key frames at the same percentages.

```xml
<DoubleAnimationUsingKeyFrames Storyboard.TargetProperty="X">
  <SplineDoubleKeyFrame KeyTime="0:0:0.06" Value="6"  KeySpline="0.22,1 0.36,1"/>
  <SplineDoubleKeyFrame KeyTime="0:0:0.12" Value="-6" KeySpline="0.22,1 0.36,1"/>
  <SplineDoubleKeyFrame KeyTime="0:0:0.16" Value="4"  KeySpline="0.22,1 0.36,1"/>
  <SplineDoubleKeyFrame KeyTime="0:0:0.20" Value="0"/>
</DoubleAnimationUsingKeyFrames>
```

**Notes.** Exact. The 3s auto-revert is app logic (a `DispatcherTimer`).

---

### 19. Skeleton loader & reveal  *(feedback)*

**What happens.** A skeleton pulses opacity (1 → 0.5 → 1, 1000ms linear). When data lands, skeleton cross-fades to content which unblurs (~3.5px → 0) over 400ms.

**Motion breakdown.**
- Pulse: opacity 1→0.5→1, `linear`, 1000ms, loop.
- Reveal: cross-fade + blur small→0, `ease-in-out`, `slow` 400ms.

**WinUI mapping.** Pulse = looping `DoubleAnimation` on Opacity (`AutoReverse`, `RepeatBehavior=Forever`). Reveal = opacity cross-fade + Win2D blur.

```xml
<DoubleAnimation Storyboard.TargetProperty="Opacity" From="1" To="0.5"
   Duration="0:0:0.5" AutoReverse="True" RepeatBehavior="Forever"/>
```

**Notes.** Pulse exact; reveal blur via Win2D.

---

### 20. Like button  *(feedback, particles)*

**What happens.** Heart fills (150ms), the button springs (scale 1 → 0.82 → 1, 350ms with a strong back-out `0.34,1.96`), and 8 dots burst radially to ~20px over ~600ms with per-particle randomized angle/velocity/delay/size/end-scale, so no two bursts match.

**Motion breakdown.**
- Fill 150ms; pop scale keyframes `1→0.82→1`, ease `0.34,1.96,0.64,1`, 350ms.
- Particles: 8, radial (`360/8 * i ± 16°`), magnitude `20 * (0.68–1.18)`, dur `600 * (0.78–1.22)`, delay `0–70ms`, end-scale `0.35–0.75`.

**WinUI mapping.** Pop = spring or the back-out curve on `Scale`. Particles = 8 Composition `SpriteVisual`s with per-particle offset keyframe animations to `(cos·mag, sin·mag)`, opacity 0→1→0, staggered `DelayTime`, randomized in code.

```csharp
for (int i=0;i<8;i++){
  double ang = (360.0/8*i + (rng.NextDouble()*2-1)*16) * Math.PI/180;
  double mag = 20 * (0.68 + rng.NextDouble()*0.5);
  var off = compositor.CreateVector3KeyFrameAnimation();
  off.DelayTime = TimeSpan.FromMilliseconds(rng.Next(0,70));
  off.InsertKeyFrame(1f, new Vector3((float)(Math.Cos(ang)*mag),(float)(Math.Sin(ang)*mag),0));
  off.Duration = TimeSpan.FromMilliseconds(600*(0.78+rng.NextDouble()*0.44));
  dot[i].StartAnimation("Offset", off); /* + opacity + scale */
}
```

**Notes.** Fully reproducible; Composition particles map the CSS-var randomization cleanly.

---

### 21. Checkbox check  *(feedback, stroke draw)*

**What happens.** Box fills (150ms) and the checkmark draws on via a stroke path (350ms, `smoothOut`); uncheck reverses in 150ms.

**Motion breakdown.** Box fill 150ms; path `stroke-dashoffset` → 0, 350ms, `smoothOut`, delay 0; uncheck 150ms.

**WinUI mapping.** Same as Success check draw: `Path` + animated `StrokeDashOffset` (350ms), plus a fill color/opacity animation on the box.

**Notes.** Exact.

---

### 22. Icon swap  *(feedback)*

**What happens.** Icon A scales down (from 0.25) and blurs out while icon B scales up and unblurs — a scale+blur cross-swap. 250ms.

**Motion breakdown.** Scale 0.25 ↔ 1; Blur small ↔ 0; Opacity cross-fade. Easing `ease-in-out`; `fast` 250ms.

**WinUI mapping.** Two stacked icons, Composition scale (0.25→1) + opacity cross-fade + Win2D blur, 250ms `ease-in-out` (KeySpline 0.42,0 0.58,1).

**Notes.** Exact minus blur.

---

### 23. Tabs sliding  *(navigation)*

**What happens.** A pill indicator slides under the active tab, tweening both `translateX` and `width` to the measured position of the clicked tab. 250ms.

**Motion breakdown.** Translation X + width tween to `tab.offsetLeft` / `offsetWidth`. Easing `smoothOut`; `fast` 250ms. Re-snaps (no anim) on resize.

**WinUI mapping.** Measure the selected tab's `TransformToVisual` origin + `ActualWidth`; animate the pill's `Offset.X` and `Width`. `Offset.X` via Composition; `Width` via Storyboard (or a Composition size animation on a backing visual).

```csharp
var t = tab.TransformToVisual(tabHost).TransformPoint(new Point(0,0));
var ox = compositor.CreateScalarKeyFrameAnimation();
ox.InsertKeyFrame(1f,(float)t.X, smoothOut); ox.Duration = TimeSpan.FromMilliseconds(250);
pillVisual.StartAnimation("Offset.X", ox);
// width: DoubleAnimation on pill.Width to tab.ActualWidth, 250ms, KeySpline 0.22,1 0.36,1
```

**Notes.** Exact. `NavigationView`/`Pivot` have their own indicator; hand-roll for this precise feel. `Selector`-based indicator via `Grid` + Composition is idiomatic.

---

### 24. Learn more hover  *(navigation, pure CSS)*

**What happens.** On hover a chevron shifts 2px and "opens" (an arrowhead spreads ~8°). 350ms.

**Motion breakdown.** Chevron `translateX(2px)`; arms spread `±8°` (spread param); easing `smoothOut`; 350ms in/out.

**WinUI mapping.** `PointerEntered`/`Exited` → Composition offset (2px) + `RotationAngleInDegrees` on the two arm visuals (±8°). Or a XAML `VisualStateManager` with `PointerOver` state and rotate transforms.

**Notes.** Exact. Pointer hover states are `PointerEntered`/`PointerExited` in WinUI (no `:hover` — no hover on touch).

---

### 25. Input clear with dissolve  *(input)*

**What happens.** Clearing the field dissolves text per-word: each word flies up (`distance-medium` 12px), blurs (~3.5px), and fades, with a glowing streak whose per-word rise→peak→fall envelope is driven per-frame. New text flies in on the slow clock. ~1000ms clear.

**Motion breakdown.**
- Per-word: `translateY(12px)`, blur ~3.5px, opacity → 0, with a phase-offset glow (peak at 15% of a 1000ms clear, spread 1.5).
- In/out text: `distance-medium` fly, `slow` 400ms, `smoothOut`.
- The glow envelope is per-frame JS (can't be a static keyframe).

**WinUI mapping.** Split text into per-word `TextBlock`s; Composition offset+opacity+blur per word with staggered delays. The glow streak = an animated gradient/`SpriteVisual` whose opacity follows a rise→peak→fall curve — drive it with a `ScalarKeyFrameAnimation` (0 → 1 at 15% → 0) rather than per-frame code.

**Notes.** The per-frame envelope becomes a 3-keyframe Composition animation (peak at 0.15). Blur via Win2D. Otherwise reproducible.

---

### 26. Toggle  *(input, double-bounce)*

**What happens.** The thumb slides ~14.66px with a **double bounce**: overshoots by 1px past the end, dips back 0px, then settles. 350ms.

**Motion breakdown.**
- Translation: 0 → travel(14.66px) with keyframes at 55% (travel+1px), 80% (travel−0px), 100% (travel).
- Easing `0.34,1.35,0.64,1` (back-out); 350ms. Off reverses.

**WinUI mapping.** `ToggleSwitch` has its own thumb animation; for this exact double-bounce use a Composition **spring** on the thumb `Offset.X` (springs naturally produce the settle), or a keyframe animation replicating the 55/80/100% stops.

```csharp
var s = compositor.CreateSpringScalarAnimation();
s.DampingRatio = 0.55f; s.Period = TimeSpan.FromMilliseconds(40);
s.FinalValue = 14.66f;
thumbVisual.StartAnimation("Offset.X", s);
```

**Notes.** Spring is the cleaner match for "double bounce" than replicating keyframe stops.

---

### 27. Avatar group hover  *(hover, distance falloff)*

**What happens.** Hovering an avatar lifts it (−4px) and scales it 1.05; neighbors lift less by a distance falloff (`lift * 0.45^distance`). Enter uses a clean `smoothOut`; leave uses a **bouncy** `bounceStrong` spring return. 320ms.

**Motion breakdown.**
- Per-item `--shift = -4 * 0.45^|i-active|`; hovered `scale 1.05`.
- Enter easing `smoothOut`; leave easing `bounceStrong` (0.34,3.85,0.64,1). 320ms.

**WinUI mapping.** On `PointerEntered` of an item, compute each sibling's lift by index distance and animate `Offset.Y`; hovered gets `Scale 1.05`. Enter with `smoothOut` cubic-bezier; on `PointerExited`, return with a **spring** (`DampingRatio ≈ 0.4`) for the bouncy settle.

```csharp
void Hover(int active){
  for(int i=0;i<items.Count;i++){
    float shift = -4f * MathF.Pow(0.45f, Math.Abs(i-active));
    var a = compositor.CreateScalarKeyFrameAnimation();
    a.InsertKeyFrame(1f, shift, smoothOut); a.Duration = TimeSpan.FromMilliseconds(320);
    ElementCompositionPreview.GetElementVisual(items[i]).StartAnimation("Offset.Y", a);
  }
}
// On exit: spring Offset.Y -> 0, DampingRatio 0.4 (bouncy)
```

**Notes.** Exact, and the direction-aware easing (clean in / bouncy out) maps perfectly onto keyframe-in / spring-out.

---

### 28. Card stack hover  *(hover, spring fan)*  — *reconstructed*

**What happens.** A stack of cards fans out on hover with a spring — each card translates/rotates to a spread position with overshoot, then springs back on leave.

**Motion breakdown.** Per-card offset + small rotation to a fanned layout; spring easing (overshoot); reverse on leave. Not inlined on the free tier.

**WinUI mapping.** On hover, per-card Composition `Offset` + `RotationAngleInDegrees` to fan targets via `SpringVector3NaturalMotionAnimation` (offset) and `SpringScalarNaturalMotionAnimation` (rotation). Set `CenterPoint` to a bottom corner so rotation pivots like a hand of cards.

**Notes.** WinUI springs make this arguably nicer than the CSS version. Bespoke layout math, but no platform gap.

---

### 29. 3D tilt  *(pointer 3D)*

**What happens.** A card tilts toward the cursor (rotateX/Y up to ~32–40°) with perspective 1000px, and a glare highlight tracks the pointer. Follow ~400ms; return to flat ~1000ms; glare fades 300ms.

**Motion breakdown.**
- Rotation: `rotateY = (px-0.5)*max`, `rotateX = (0.5-py)*max`, max 32–40°.
- Perspective 1000px; glare radial-gradient at pointer, opacity ~0.32.
- Easing `smoothOut`; follow 400ms, return 1000ms.

**WinUI mapping.** Easiest: XAML **`PlaneProjection`** (`RotationX`/`RotationY`, built-in perspective). Richer: Composition with `RotationAxis` + a perspective `TransformMatrix` on the parent. Glare = a radial `SpriteVisual` whose `Offset` follows the pointer.

```xml
<Grid PointerMoved="OnMove" PointerExited="OnLeave">
  <Grid.Projection><PlaneProjection x:Name="Tilt"/></Grid.Projection>
</Grid>
```
```csharp
void OnMove(object s, PointerRoutedEventArgs e){
  var p = e.GetCurrentPoint((UIElement)s).Position; var r=((FrameworkElement)s).RenderSize;
  Tilt.RotationY = (p.X/r.Width - 0.5) * 32;
  Tilt.RotationX = (0.5 - p.Y/r.Height) * 32;   // animate toward these for the 400ms follow
}
```

**Notes.** `PlaneProjection` bakes a fixed perspective; for exact 1000px use Composition perspective. Tilt/glare otherwise faithful; drive the follow via short Composition animations toward the target angles.

---

### 30. Image open tilt  *(pointer 3D)*  — *reconstructed*

**What happens.** iPadOS-style: an image zooms open with a 3D tilt and a slight page "bend" (rotateX/Y with translateZ, ~45% mid-keyframe), settling flat. Close reverses with a smaller counter-tilt (see `pv2a`/`pv1s` keyframes).

**Motion breakdown.** `rotateX/rotateY` peak at 45% of the timeline, `translateZ` in/out, scale/opacity fade-in (`pv1a`: 0.96→1). Perspective-based bend. Canvas/Pro-style; not inlined free.

**WinUI mapping.** Composition with `RotationAngleInDegrees` on X and Y axes keyframed (0 → peak at 45% → 0), `Offset.Z`/`Translation.Z` for depth, `Scale` 0.96→1, under a parent `CompositionPerspective`. The "bend" needs either a mesh (Win2D/`CompositionMesh`) or is approximated by combined X/Y rotation.

**Notes.** True page-bend (non-affine warp) isn't available in stock Composition; approximate with combined-axis rotation + perspective. Everything else maps.

---

### 31. Pro — Gradient text  *(Pro)*  — *reconstructed*

**What happens.** Colour washes orbit the letters on a loop — a multi-stop gradient whose positions cycle (`pv1v` 4-phase wave) with an animated `hue-rotate` (`pv2j`, 0 → −360°, saturate 1.3).

**WinUI mapping.** Text-shaped mask (`CompositionMaskBrush` over a Win2D text surface) filled by a multi-stop `CompositionLinearGradientBrush` with animated `Offset`/`AnchorPoint` on phase offsets, plus a Win2D `HueRotationEffect` animated 0 → −360° looping.

**Notes.** Pro/locked; reconstructed from the leaked keyframes. Doable in Composition + Win2D, bespoke.

---

### 32. Pro — Delete with smoky dissolve  *(Pro)*  — *reconstructed*

**What happens.** An image shreds into strips/particles that drift and fall into smoke as it deletes — a particle/dissolve effect over the image.

**WinUI mapping.** Slice the image into a grid of Composition `SpriteVisual`s (via `CompositionVisualSurface` of sub-rects), then animate each with randomized `Offset`, `Opacity`, `RotationAngle`, and a Win2D `GaussianBlur`/`TurbulenceEffect` for the smoke. Win2D turbulence + per-tile keyframes gives the shred-to-smoke read.

**Notes.** Pro/locked; heaviest effect here. No stock shortcut — Win2D particle work.

---

## Part 5 — Cross-reference tables

### Curve reuse (port these `KeySpline`s once)

| Curve | KeySpline | Transitions using it |
|---|---|---|
| smoothOut `0.22,1,0.36,1` | `0.22,1 0.36,1` | Modal, dropdown, panel, toast, page, tabs, resize, texts reveal, shake, success, learn-more |
| ease-in-out `0.42,0,0.58,1` | `0.42,0 0.58,1` | Icon swap, text swap |
| ease-out `0,0,0.58,1` | `0,0 0.58,1` | Tooltip |
| back-out `0.34,~1.3,0.64,1` | `0.34,1.35 0.64,1` | Toggle, success bob, badge |
| strong back `0.34,1.96,0.64,1` | `0.34,1.96 0.64,1` | Like pop |
| expo-out `0.16,1,0.3,1` | `0.16,1 0.3,1` | Counter reel |
| bounceStrong `0.34,3.85,0.64,1` | → **spring** DampingRatio ≈0.4 | Avatar return, card stack |

### API selection cheat-sheet

| If the web does… | Reach for… |
|---|---|
| a `transition` on a toggled class | Composition `ImplicitAnimationCollection` |
| a multi-stop `@keyframes` | `Storyboard` + `SplineDoubleKeyFrame` |
| overshoot / bounce / "double bounce" | `Spring*NaturalMotionAnimation` |
| `filter: blur()` | Composition + Win2D `GaussianBlurEffect` (no XAML path) |
| a masked gradient sweep | `CompositionLinearGradientBrush` + `CompositionMaskBrush` |
| SVG stroke draw | `Path.StrokeDashOffset` animation |
| page / forward-back | `Frame` + `SlideNavigationTransitionInfo`, or `ConnectedAnimationService` |
| 3D pointer tilt | `PlaneProjection` (simple) / Composition perspective (exact) |
| particles | Composition child visuals + spring/keyframe offsets |
| grid-rows / auto-height | measure content, animate `Height`, reset to `Auto` |

### The persistent platform gaps

1. **Animatable blur** — every blur-bearing transition (panel, toast, icon swap, text swap, page, number pop-in, skeleton, success, clear-input) needs Win2D. Budget for it once with the Part 2 helper.
2. **Auto-height / `fr` tween** (accordion) — no equivalent; measure-then-animate.
3. **`CornerRadius` tween** (dropdown morph) — not Storyboard-animatable; interpolate on a render tick.
4. **Non-affine warp / "bend"** (image open tilt, smoky dissolve) — needs mesh/Win2D; combined-axis rotation approximates.
5. **Text-as-gradient-mask** (shimmer, pro gradient) — requires rendering glyphs to a Composition surface; heavier than `background-clip: text`.

Everything else — offset, scale, rotation, opacity, springs, staggers, cubic-bezier easing, clip reveals, stroke draws, connected/page transitions — has a faithful native mapping, and in the overshoot cases (springs) WinUI arguably improves on the original.

---

## Appendix — token resources for WinUI

Drop these into `App.xaml` and reference by key so the whole system stays consistent, exactly like the site's token files.

```xml
<ResourceDictionary>
  <!-- Durations (ms) -->
  <x:Double x:Key="DurStagger">40</x:Double>
  <x:Double x:Key="DurMicro">80</x:Double>
  <x:Double x:Key="DurQuick">150</x:Double>
  <x:Double x:Key="DurFast">250</x:Double>
  <x:Double x:Key="DurMedium">350</x:Double>
  <x:Double x:Key="DurSlow">400</x:Double>
  <x:Double x:Key="DurVerySlow">500</x:Double>

  <!-- Easing (KeySpline control points as strings, or build KeySpline objects in code) -->
  <!-- smoothOut 0.22,1 0.36,1 | inOut 0.42,0 0.58,1 | out 0,0 0.58,1 -->
  <!-- bounce 0.34,1.36 0.64,1 | bounceStrong -> spring DampingRatio 0.4 -->

  <!-- Distances (px) -->
  <x:Double x:Key="DistMicro">4</x:Double>
  <x:Double x:Key="DistSmall">6</x:Double>
  <x:Double x:Key="DistBase">8</x:Double>
  <x:Double x:Key="DistMedium">12</x:Double>
  <x:Double x:Key="DistLarge">30</x:Double>

  <!-- Blur (px, Win2D) -->  <!-- small 2 | medium 3 | large 8 -->
  <!-- Scale -->             <!-- large .96 | medium .97 | small .98 | tiny .99 -->
</ResourceDictionary>
```

*Source of all values: transitions.dev inlined React snippets, paired CSS, and motion-token files (duration / easing / distance / blur / scale), extracted July 2026. Canvas/Pro entries marked "reconstructed" are from observed behavior and the site's leaked keyframe names.*

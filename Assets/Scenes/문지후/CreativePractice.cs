using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class CreativePractice : MonoBehaviour
{
    [SerializeField] TMP_InputField input;
    [SerializeField] 써야하는글의코드 prompt;
    [SerializeField] Image background;
    [SerializeField] RectTransform playerShadow;
    [SerializeField] 문장불러오기 source;
    [SerializeField] MinecraftSkinCanvas avatar;
    [SerializeField] RectTransform rain, zombie, lightning, stars, particles, hearts;
    [SerializeField] RectTransform shadow;
    [SerializeField] CreativeZombieSkin zombieSkin;
    [SerializeField] CreativeFeedback feedback;
    [SerializeField] 스탯기록용 stats;
    [SerializeField] AudioSource effects, ambience;
    [SerializeField] AudioClip rainSound, thunderSound, grassSound, zombieSound, portalSound, orbSound, popSound;
    readonly List<string> deck = new();
    readonly System.Random shuffle = new();
    const string SummonZombie = "summon minecraft:zombie ~ ~ ~";
    const string KillZombie = "kill @e[type=zombie]";
    int zombieCount;
    bool zombieAlive => zombieCount > 0;
    float baseScale, floorY;
    bool spectator;
    int remaining;

    // 이 씬의 문장 목록에만 추가한다. 기존 데이터와 같은 형식으로 슬래시는 생략한다.
    [SerializeField] string[] commands = {
        "time set day", "time set noon", "time set 12000", "time set night",
        "time set midnight", "weather clear", "weather rain", "weather thunder",
        "summon lightning_bolt", "tp @s ~5 ~ ~", "tp @s ~-5 ~ ~", "tp @s ~ ~5 ~",
        "tp @s ~ ~ ~ ~180 ~", "effect give @s jump_boost 5",
        "effect give @s levitation 2", "effect give @s speed 5",
        "effect give @s regeneration 5", "effect give @s instant_health",
        "effect give @s glowing 5",
        "attribute @s scale base set 2", "attribute @s scale base set 0.5",
        "gamemode spectator", "gamemode creative", "xp add @s 10 levels",
        "effect give @s slow_falling 5", "effect give @s night_vision 10",
        "effect give @s strength 5", "effect give @s blindness 3",
        "effect give @s nausea 5"
    };

    TMP_Text target;
    TMP_SelectionCaret selectionCaret;
    int highlightedIndex;
    float commandWidth;
    float viewportRight;
    float measuredWidth;
    readonly Dictionary<int, int> pairs = new();
    Coroutine motion;
    Vector2 origin;
    float yaw, scale;
    Color sky;
    Color daylight = Color.white, weather = Color.white;
    Vector2 spawn;
    struct Drop
    {
        public RectTransform rect;
        public float x, height, ground, speed, length, wind, splash;
    }
    Drop[] drops;
    Image[] motes;

    IEnumerator Start()
    {
        // 스킨은 Awake에서 Canvas 끝에 붙는다. 이 씬의 월드 레이어에만 배치한다.
        Transform player = avatar.transform.Find("Avatar Skin");
        if (player != null) player.SetSiblingIndex(playerShadow.GetSiblingIndex() + 1);

        // 문장불러오기와 SkinController의 Start가 끝난 뒤 기존 참조를 사용한다.
        yield return null;
        target = prompt.GetComponent<TMP_Text>();
        origin = avatar.CurrentPosition;
        yaw = avatar.CurrentYaw;
        scale = avatar.AvatarScale;
        baseScale = scale;
        floorY = origin.y - scale * 96;
        zombieCount = zombie.gameObject.activeSelf ? 1 : 0;
        sky = background.color;
        spawn = zombie.anchoredPosition;
        if (zombieAlive) zombieSkin.Arrange(zombieCount, origin.x, scale);
        ambience.clip = rainSound;
        ambience.loop = true;
        drops = new Drop[rain.childCount];
        for (int i = 0; i < drops.Length; i++)
        {
            drops[i].rect = (RectTransform)rain.GetChild(i);
            ResetDrop(ref drops[i], Random.value);
        }
        motes = particles.GetComponentsInChildren<Image>(true);
        foreach (var item in source.크리에이티브_단문_불러오기())
            if (!deck.Contains(item.text)) deck.Add(item.text);
        foreach (string command in commands)
            if (!deck.Contains(command)) deck.Add(command);
        deck.AddRange(CreativeExamples.Preview.Keys);
        target.OnPreRenderText += Highlight;
        selectionCaret = input.textViewport.GetComponentInChildren<TMP_SelectionCaret>(true);
        viewportRight = input.textViewport.offsetMax.x;
        // TMP는 LatePreRender에서 커서와 입력문 위치를 최종 보정한다.
        Canvas.willRenderCanvases += FollowInput;
        Draw();
        input.characterLimit = 0;
        input.onFocusSelectAll = false;
        input.onValidateInput = SkipPrefix;
        input.onValueChanged.AddListener(Grade);
        input.onSubmit.AddListener(Enter);
        input.ActivateInputField();
    }

    void ShuffleDeck()
    {
        remaining = deck.Count;
        for (int i = remaining - 1; i > 0; i--)
        {
            int j = shuffle.Next(i + 1);
            (deck[i], deck[j]) = (deck[j], deck[i]);
        }

        // 뒤에서부터 뽑는다. 이전 바퀴에서 살아남은 좀비는 먼저 처치한다.
        int summon = deck.IndexOf(SummonZombie);
        int kill = deck.IndexOf(KillZombie);
        if (summon >= 0 && kill >= 0 && (zombieAlive ? summon > kill : kill > summon))
            (deck[summon], deck[kill]) = (deck[kill], deck[summon]);

        int last = remaining - 1;
        if (deck[last] == target.text)
        {
            int other = deck.FindIndex(c => c != target.text && c != SummonZombie && c != KillZombie);
            if (other >= 0) (deck[other], deck[last]) = (deck[last], deck[other]);
        }
    }

    void Draw()
    {
        string next;
        do
        {
            if (remaining == 0) ShuffleDeck();
            next = deck[--remaining];
            // 오타로 선행 명령이 실행되지 않았다면 불가능한 후속 문제는 건너뛴다.
        } while (next == KillZombie && !zombieAlive);
        pairs.Clear();
        var stack = new Stack<int>();
        int quote = -1;
        for (int i = 0; i < next.Length; i++)
        {
            char c = next[i];
            if (c == '"')
            {
                if (quote < 0) quote = i;
                else
                {
                    pairs[quote] = i;
                    pairs[i] = quote;
                    quote = -1;
                }
                continue;
            }
            if (quote >= 0) continue;
            if ("{[(".Contains(c)) stack.Push(i);
            else if ("}])".Contains(c) && stack.Count > 0)
            {
                int open = stack.Pop();
                pairs[open] = i;
                pairs[i] = open;
            }
        }
        highlightedIndex = 0;
        input.stringPosition = 0;
        input.textComponent.rectTransform.anchoredPosition = Vector2.zero;
        FollowInput();
        target.text = next;
        commandWidth = target.GetPreferredValues(next, Mathf.Infinity, Mathf.Infinity).x;
        FitViewport();
        target.ForceMeshUpdate();
    }

    void FitViewport()
    {
        measuredWidth = ((RectTransform)target.rectTransform.parent).rect.width;
        if (measuredWidth <= 0) return;
        // 두 줄의 왼쪽 시작점은 그대로 두고, 긴 문장에서만 입력 커서 오른쪽에
        // 다음 글자를 읽을 여백을 남긴다. 실제 스크롤은 TMP_InputField 한 곳에서 처리한다.
        float preview = commandWidth + input.caretWidth > measuredWidth
            ? Mathf.Min(measuredWidth * .28f, 180f) : 0f;
        var right = input.textViewport.offsetMax;
        right.x = viewportRight - preview;
        input.textViewport.offsetMax = right;
    }

    void FollowInput()
    {
        if (!isActiveAndEnabled || !target || !input) return;
        // TMP의 캐럿은 입력 글자와 별개인 형제 오브젝트다. 문장 교체로
        // 스크롤을 직접 초기화한 경우에도 같은 프레임에 둘을 일치시킨다.
        var offset = input.textComponent.rectTransform.anchoredPosition;
        if (selectionCaret && selectionCaret.rectTransform.anchoredPosition != offset)
            selectionCaret.rectTransform.anchoredPosition = offset;
        var line = target.rectTransform;
        if (!Mathf.Approximately(line.anchoredPosition.x, offset.x))
            line.anchoredPosition = new Vector2(offset.x, line.anchoredPosition.y);
    }

    // 두 줄에 이미 표시된 명령어 접두사는 입력해도 중복시키지 않는다.
    static char SkipPrefix(string text, int index, char c) => index == 0 && c == '/' ? '\0' : c;

    void OnDestroy()
    {
        Canvas.willRenderCanvases -= FollowInput;
        if (target) target.OnPreRenderText -= Highlight;
        if (!input) return;
        input.onValidateInput = null;
        input.onSubmit.RemoveListener(Enter);
        input.onValueChanged.RemoveListener(Grade);
    }

    // 정답 비교는 표시와 통계에만 사용한다. 길이 초과로 제출하지 않는다.
    void Grade(string value)
    {
        if (value.Length > 0) stats.입력시작();
        int count = Mathf.Min(value.Length, target.text.Length);
        prompt.오타수 = value.Length - count;
        for (int i = 0; i < count; i++)
            if (value[i] != target.text[i]) prompt.오타수++;
        target.ForceMeshUpdate();
    }

    void Highlight(TMP_TextInfo info)
    {
        string typed = input.text;
        string goal = target.text;
        highlightedIndex = Mathf.Clamp(input.stringPosition, 0, typed.Length);
        int partner = pairs.TryGetValue(highlightedIndex, out int other) ? other : -1;
        bool quoted = false;
        for (int i = 0; i < Mathf.Min(info.characterCount, goal.Length); i++)
        {
            char c = goal[i];
            if (c == '"') quoted = !quoted;
            var ch = info.characterInfo[i];
            if (!ch.isVisible) continue;
            Color32 color = c switch
            {
                '"' => new Color32(255, 213, 119, 255),
                _ when quoted => new Color32(255, 244, 188, 255),
                '{' or '}' => new Color32(105, 233, 255, 255),
                '[' or ']' => new Color32(229, 155, 255, 255),
                '(' or ')' => new Color32(255, 164, 101, 255),
                _ => new Color32(240, 240, 240, 255)
            };
            if (i < typed.Length) color = new Color32(123, 230, 125, 255);
            if (i == highlightedIndex || i == partner) color = new Color32(255, 245, 64, 255);
            if (i < typed.Length && c != typed[i]) color = new Color32(255, 100, 100, 255);
            var colors = info.meshInfo[ch.materialReferenceIndex].colors32;
            for (int j = 0; j < 4; j++) colors[ch.vertexIndex + j] = color;
        }
    }

    string ResolveCommand(string value)
    {
        string command = value.Trim();
        if (command.StartsWith("/")) command = command.Substring(1);
        // SNBT 내부 문자열과 키는 대소문자 및 공백을 보존한다.
        if (CreativeExamples.Preview.ContainsKey(command)) return command;
        command = string.Join(" ", command.Split(new[] { ' ', '\t' }, System.StringSplitOptions.RemoveEmptyEntries)).ToLowerInvariant();
        if (command.StartsWith("effect give "))
        {
            string[] words = command.Split(' ');
            if (words.Length >= 4 && (words[2] == "@s" || words[2] == "@p"))
            {
                string effect = words[3];
                if (effect.StartsWith("minecraft:")) effect = effect.Substring(10);
                string key = "effect give @s " + effect;
                foreach (string supported in commands)
                    if (supported == key || supported.StartsWith(key + " ")) return supported;
            }
        }
        switch (command)
        {
            case "summon zombie":
            case "summon zombie ~ ~ ~":
            case "summon minecraft:zombie": return SummonZombie;
            case "kill @e[type=minecraft:zombie]": return KillZombie;
            case "summon minecraft:lightning_bolt": return "summon lightning_bolt";
            default: return command;
        }
    }

    void Enter(string value)
    {
        string command = ResolveCommand(value);
        if (command.Length == 0)
        {
            StartCoroutine(Resume());
            return;
        }
        feedback.Submit(value == target.text);
        if (deck.Contains(command) && (command != KillZombie || zombieAlive))
        {
            if (motion != null) StopCoroutine(motion);
            RestoreWorld();
            motion = StartCoroutine(Play(command));
        }
        // 공용 초기화 함수가 목표 길이를 더하므로 초과분과 누락분만 보정한다.
        stats.완료한입력글자수 += Mathf.Max(0, value.Length - target.text.Length);
        prompt.오타수 += Mathf.Max(0, target.text.Length - value.Length);
        prompt.춘배야지금쓰는중인거초기화해라();
        Draw();
    }

    IEnumerator Resume()
    {
        yield return null;
        input.ActivateInputField();
        input.MoveTextEnd(false);
    }

    void LateUpdate()
    {
        if (!target) return;
        // 방향키와 마우스로 커서만 옮기면 onValueChanged가 발생하지 않는다.
        if (input.isFocused && highlightedIndex != input.stringPosition)
            target.ForceMeshUpdate();
        if (!Mathf.Approximately(measuredWidth, ((RectTransform)target.rectTransform.parent).rect.width))
            FitViewport();
        Vector2 position = avatar.CurrentPosition;
        float lift = Mathf.Max(0, position.y - floorY - avatar.AvatarScale * 96);
        playerShadow.anchoredPosition = new Vector2(position.x, floorY);
        playerShadow.localScale = Vector3.one * (avatar.AvatarScale / baseScale) * Mathf.Lerp(1, .65f, lift / 50);
        if (rain.gameObject.activeSelf) Rainfall();
        if (ambience.isPlaying)
        {
            float volume = rain.gameObject.activeSelf ? .34f : 0;
            ambience.volume = Mathf.MoveTowards(ambience.volume, volume, Time.deltaTime * .65f);
            if (volume == 0 && ambience.volume == 0) ambience.Stop();
        }
    }

    void ResetDrop(ref Drop d, float phase)
    {
        float depth = Random.value;
        d.ground = Mathf.Lerp(60, 19, depth);
        d.height = phase * Mathf.Max(50, ((RectTransform)transform).rect.height * .43f - d.ground);
        d.x = Random.Range(-227f, 246f);
        d.speed = Mathf.Lerp(320, 620, depth);
        d.length = Mathf.Lerp(8, 21, depth);
        d.wind = Random.Range(.065f, .115f);
        d.splash = 0;
        d.rect.localRotation = Quaternion.Euler(0, 0, -Mathf.Atan(d.wind) * Mathf.Rad2Deg);
        d.rect.sizeDelta = new Vector2(.8f + depth, d.length);
    }

    void Rainfall()
    {
        for (int i = 0; i < drops.Length; i++)
        {
            ref Drop d = ref drops[i];
            if (d.height > 0)
            {
                float dy = d.speed * Time.deltaTime;
                d.height = Mathf.Max(0, d.height - dy);
                d.x -= dy * d.wind;
                d.rect.anchoredPosition = new Vector2(d.x, d.ground + d.height + d.length * .5f);
                continue;
            }
            // 빗줄기 하나를 그대로 튀어 오르는 물방울로 사용한다.
            d.splash += Time.deltaTime;
            float u = Mathf.Min(1, d.splash / .105f);
            d.rect.sizeDelta = new Vector2(4 - 2 * u, 1.6f);
            d.rect.anchoredPosition = new Vector2(d.x + (i % 2 == 0 ? 6 : -6) * u,
                d.ground + 14 * u * (1 - u));
            if (u >= 1)
            {
                ResetDrop(ref d, 1);
                d.rect.anchoredPosition = new Vector2(d.x, d.ground + d.height);
            }
        }
    }

    void RestoreWorld()
    {
        avatar.SetPositionImmediate(origin);
        avatar.SetYawImmediate(yaw);
        avatar.SetAvatarScale(scale);
        background.color = sky;
        lightning.gameObject.SetActive(false);
        particles.gameObject.SetActive(false);
        hearts.gameObject.SetActive(false);
        zombie.gameObject.SetActive(zombieAlive);
        zombie.localScale = Vector3.one;
        zombie.localRotation = Quaternion.identity;
        zombie.anchoredPosition = spawn;
        shadow.gameObject.SetActive(true);
        shadow.anchoredPosition = Vector2.zero;
        if (zombieAlive)
        {
            zombieSkin.Pose(0);
            zombieSkin.Arrange(zombieCount, origin.x, scale);
        }
    }

    IEnumerator Play(string command)
    {
        if (command == KillZombie && !zombieAlive) yield break;
        if (CreativeExamples.Preview.TryGetValue(command, out string preview))
        {
            if (command.StartsWith("execute ")) command = command.Substring(command.IndexOf(" run ", System.StringComparison.Ordinal) + 5);
            if (command == "summon zombie ~ ~ ~") command = SummonZombie;
            else if (command.StartsWith("summon lightning_bolt ")) command = "summon lightning_bolt";
            else if (!command.StartsWith("tp ")) feedback.Preview(command, preview);
        }
        // 연출이 도중에 끊겨도 다음 명령은 이미 적용된 상태에서 시작한다.
        float previousYaw = yaw, previousScale = scale;
        float previousHover = spectator ? 25 : 0;
        Color before = sky;
        switch (command)
        {
            case SummonZombie:
                zombieCount++;
                zombie.gameObject.SetActive(true);
                break;
            case KillZombie: zombieCount = 0; break;
            case "tp @s ~5 ~ ~": origin.x += 52; break;
            case "tp @s ~-5 ~ ~": origin.x -= 52; break;
            case "tp @s ~ ~ ~ ~180 ~": yaw = Mathf.Repeat(yaw + 180, 360); break;
            case "attribute @s scale base set 2": scale = baseScale * 2; break;
            case "attribute @s scale base set 0.5": scale = Mathf.Max(.25f, baseScale * .5f); break;
            case "gamemode spectator": spectator = true; break;
            case "gamemode creative": spectator = false; break;
            case "time set midnight": daylight = new Color(.23f,.3f,.55f); break;
            case "time set night": daylight = new Color(.36f,.45f,.72f); break;
            case "time set 12000": daylight = new Color(1,.67f,.48f); break;
            case "weather rain": weather = new Color(.64f,.75f,.88f); break;
            case "weather thunder": weather = new Color(.46f,.52f,.68f); break;
            case "time set day":
            case "time set noon": daylight = Color.white; break;
            case "weather clear": weather = Color.white; break;
        }
        float hover = spectator ? 25 : 0;
        float edge = 242 - 72 * scale;
        origin.x = Mathf.Clamp(origin.x, -edge, edge);
        origin.y = floorY + 96 * scale + hover;
        if (zombieAlive) zombieSkin.Arrange(zombieCount, origin.x, scale);
        if (command.StartsWith("effect give ")) feedback.ShowEffect(command, origin, scale);
        sky = daylight * weather;
        rain.gameObject.SetActive(weather != Color.white);
        if (rain.gameObject.activeSelf && !ambience.isPlaying) ambience.Play();
        stars.gameObject.SetActive(daylight.r < .5f && weather == Color.white);
        bool summon = command == SummonZombie;
        bool kill = command == KillZombie;
        bool heal = command.Contains("regeneration") || command.Contains("instant_health") || command.StartsWith("particle heart");
        bool xp = command.StartsWith("xp ");
        bool teleport = command.StartsWith("tp ");
        bool glow = command.Contains("glowing") || command.Contains("night_vision");
        hearts.gameObject.SetActive(heal);
        bool burst = summon || kill || teleport || xp || glow || command.StartsWith("give ") || command.StartsWith("particle ");
        particles.gameObject.SetActive(burst);
        if (burst)
        {
            particles.anchoredPosition = summon || kill
                ? spawn + zombieSkin.Slot(zombieSkin.VisibleCount - 1) + Vector2.up * 28 : origin;
            Color color = teleport ? new Color(.83f,.32f,1) : kill ? Color.white :
                glow ? Color.yellow : new Color(.58f,1,.22f);
            if (command.StartsWith("particle flame")) color = new Color(1, .48f, .12f);
            if (command.StartsWith("particle dust") || command.StartsWith("particle heart")) color = new Color(1, .2f, .4f);
            foreach (Image mote in motes) mote.color = color;
        }

        bool thunder = command == "weather thunder" || command == "summon lightning_bolt";
        bool jump = command.Contains("jump_boost");
        bool floatUp = command.Contains("levitation");
        bool slow = command.Contains("slow_falling");
        bool fall = command == "tp @s ~ ~5 ~";
        const float gravity = 610f;
        float height = jump ? 49 : floatUp ? 37 : 45;
        float fallTime = Mathf.Sqrt(2 * height / gravity);
        float apex = jump ? .09f + fallTime : floatUp ? 1.12f : 0;
        float landing = slow ? 1.6f : apex + fallTime;
        bool airborne = jump || floatUp || fall || slow;
        float duration = airborne ? landing + .18f : summon ? 1.52f : thunder ? 1.28f : .95f;
        bool impact = false, rumble = false;
        if (summon || kill) effects.PlayOneShot(zombieSound, kill ? .48f : .68f);
        else if (teleport) effects.PlayOneShot(portalSound);
        else if (xp || heal || glow) effects.PlayOneShot(orbSound, .52f);
        else if (!thunder) effects.PlayOneShot(popSound, .38f);

        for (float seconds = 0; seconds < duration; seconds += Time.deltaTime)
        {
            float t = seconds / duration;
            float arc = 4 * t * (1 - t);
            if (heal)
            {
                hearts.anchoredPosition = origin + Vector2.up * (38 + t * 38);
                hearts.localScale = Vector3.one * Mathf.Min(1, 2 * arc);
            }
            if (burst) AnimateMotes(kill ? Mathf.Max(0, (t - .4f) / .6f) : t, xp, kill);
            float pulse = Mathf.Sin(t * Mathf.PI * 4) * arc;
            Vector2 offset = Vector2.zero;
            float turn = 0, size = scale;
            Color tint = Color.Lerp(before, sky, Mathf.SmoothStep(0, 1, t * 2));
            if (airborne)
            {
                float dt = seconds - apex;
                if (slow)
                {
                    // 부드럽게 가속한 뒤 종단 속도를 유지한다.
                    float u = Mathf.Clamp01(seconds / landing);
                    offset.y = height * (1 - (u < .2f ? 2.5f * u * u : u - .1f) / .9f);
                }
                else if (floatUp && dt < 0)
                    offset.y = height * Mathf.SmoothStep(0, 1, seconds / .86f);
                else
                    offset.y = Mathf.Max(0, height - .5f * gravity * dt * dt);
                if (jump && seconds < .09f) size *= 1 - .08f * Mathf.Sin(Mathf.PI * seconds / .09f);
                if (seconds >= landing)
                {
                    if (!impact) effects.PlayOneShot(grassSound, slow ? .35f : .85f);
                    impact = true;
                    size *= 1 - (slow ? .035f : .09f) * Mathf.Sin(Mathf.PI * (seconds - landing) / .18f);
                }
            }
            else switch (command)
            {
                case "weather thunder":
                case "summon lightning_bolt":
                    if (!rumble && seconds > .16f)
                    {
                        effects.PlayOneShot(thunderSound, .7f);
                        rumble = true;
                    }
                    lightning.gameObject.SetActive(t < .12f || (t > .19f && t < .34f));
                    tint = t < .1f || (t > .22f && t < .29f) ? Color.white : sky * .65f;
                    tint.a = sky.a;
                    break;
                case "tp @p ~ ~ ~": size *= 1 - .5f * arc; turn = 360 * t; break;
                case "tp @s ~ ~ ~ ~180 ~":
                    turn = previousYaw + 180 * Mathf.SmoothStep(0, 1, t * 2) - yaw;
                    break;
                case "gamemode spectator":
                case "gamemode creative":
                    offset.y = (previousHover - hover) * (1 - Mathf.SmoothStep(0, 1, t));
                    break;
                case "effect give @s speed 5":
                    offset.x = 94 * Mathf.Pow(Mathf.Sin(t * Mathf.PI), 2);
                    offset.y = 3 * Mathf.Abs(Mathf.Sin(t * 8 * Mathf.PI));
                    break;
                case "attribute @s scale base set 2":
                case "attribute @s scale base set 0.5":
                    size = Mathf.SmoothStep(previousScale, scale, t * 1.8f);
                    break;
                case "effect give @s strength 5": size *= 1 + .65f * arc; break;
                case "effect give @s blindness 3": tint = Color.Lerp(sky, Color.black, arc); break;
                case "effect give @s nausea 5": turn = 65 * pulse; break;
                case "effect give @s night_vision 10":
                case "effect give @s glowing 5": tint = Color.Lerp(sky, Color.white, arc); break;
                case "effect give @s regeneration 5":
                case "effect give @s instant_health": size *= 1 + .13f * pulse; break;
                case SummonZombie:
                    float drop = Mathf.Max(0, 26 - gravity * seconds * seconds * .5f);
                    if (drop == 0 && !impact)
                    {
                        effects.PlayOneShot(grassSound);
                        impact = true;
                    }
                    float walk = Mathf.Clamp01((seconds - .38f) / 1.14f);
                    float step = Mathf.Sin(walk * 4 * Mathf.PI);
                    if (zombieCount == 1) zombieSkin.Pose(step);
                    float lift = drop + 1.6f * Mathf.Abs(step);
                    zombieSkin.Animate(new Vector2(8 * (1 - walk), lift), 0);
                    turn = -35 * arc;
                    break;
                case KillZombie:
                    float angle = Mathf.Min(90, 350 * seconds * seconds);
                    zombieSkin.Animate(Vector2.zero, angle);
                    shadow.gameObject.SetActive(false);
                    if (angle >= 90 && !impact)
                    {
                        effects.PlayOneShot(grassSound);
                        impact = true;
                    }
                    if (t >= .68f) zombie.gameObject.SetActive(false);
                    turn = 90 * pulse;
                    break;
            }
            size = Mathf.Max(.25f, size);
            offset.y += (size - scale) * 96;
            float wall = 242 - 72 * size;
            Vector2 nextPosition = origin + offset;
            nextPosition.x = Mathf.Clamp(nextPosition.x, -wall, wall);
            avatar.SetPositionImmediate(nextPosition);
            avatar.SetYawImmediate(yaw + turn);
            avatar.SetAvatarScale(size);
            background.color = tint;
            yield return null;
        }
        RestoreWorld();
        motion = null;
    }

    void AnimateMotes(float t, bool collect, bool kill)
    {
        for (int i = 0; i < motes.Length; i++)
        {
            float angle = i * 2.4f + t;
            float radius = (30 + i % 5 * 6) * (collect ? 1 - t : t);
            RectTransform r = motes[i].rectTransform;
            r.anchoredPosition = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;
            if (kill)
            {
                int count = zombieSkin.VisibleCount;
                r.anchoredPosition += zombieSkin.Slot(i % count) - zombieSkin.Slot(count - 1);
            }
            r.localScale = Vector3.one * (4 * t * (1 - t));
        }
    }
}

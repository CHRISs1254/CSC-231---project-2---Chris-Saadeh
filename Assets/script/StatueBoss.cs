using System.Collections;
using UnityEngine;
using UnityEngine.Rendering.Universal;   // for Light2D
using UnityEngine.UI;

// The final boss. It looks like a checkpoint statue until the player comes close.
// The fight is a loop: fly above the player, warn, slam down, get stuck (hit it now!), and send cursed souls.
// Its health is the "Hits" number in EnemyHealth.
public class StatueBoss : MonoBehaviour
{
    [Header("Fight")]
    public float wakeRange = 5f;        // wakes up when the player is this close
    public float flyHeight = 3.3f;      // how high its feet are while it flies
    public float flySpeed = 9f;
    public float followTime = 1.4f;     // flies above the player this long
    public float warningTime = 0.5f;    // stops and shakes before the slam
    public float fallSpeed = 32f;
    public float stuckTime = 2f;        // stuck in the ground after a slam
    public int souls = 2;               // cursed souls it sends (one more when angry)
    public float bigScale = 1.25f;      // it grows when it wakes up

    [Header("Flying look")]
    public float bobHeight = 0.35f;     // floats this much up and down
    public float leanAmount = 2.2f;     // leans more when this is bigger
    public float raiseAngle = 20f;      // leans back this much before the slam, sword up
    public Color trailColor = new Color(0.55f, 0.15f, 0.9f, 0.4f);    // the shadow copies
    public LayerMask groundLayer;

    [Header("Parts")]
    public GameObject eyes;             // red eyes, off while it pretends to be a statue
    public GameObject healthBar;        // the bar at the bottom of the screen
    public Image healthFill;
    public ParticleSystem dust;         // when it hits the ground
    public Sprite shadowSprite;         // white statue shape, for the shadow copies
    public ParticleSystem smoke;        // purple smoke under it while it flies
    public CursedSoul cursedSoul;       // prefab it sends at the player

    [Header("Big slam")]
    public int bigSlamEvery = 3;        // every 3rd slam is a big one (every 2nd when it's angry)
    public float bigWarningTime = 1.6f; // longer warning, so you know it's coming
    public ParticleSystem charge;       // smoke it pulls in during the warning
    public ParticleSystem groundSmoke;  // prefab: thin smoke on the whole platform = don't stay on the ground!
    public SmokeWave wave;              // prefab: the wave of smoke
    public Light2D eyeLight;

    [Header("Death")]
    public GameObject[] cracks;         // 3 pictures of glowing cracks, shown one after the other
    public Light2D innerLight;          // light that comes out of the cracks
    public GameObject pieces;           // prefab: the statue cut into stones that fall
    public FreedSoul freedSoul;         // prefab: the souls it had trapped
    public int freedSouls = 8;
    public GameObject portal;           // prefab: opens where the statue broke. This is the end of the level

    private PlayerHealth player;
    private EnemyHealth health;
    private Collider2D col;
    private CameraFollow cam;
    private Vector3 home;
    private float floorY;
    private float leftEdge;             // where the platform it stands on starts and ends
    private float rightEdge;
    private float halfHeight;           // from the middle of the picture to the feet
    private int maxHits;
    private bool fighting;
    private SpriteRenderer sr;
    private Vector3 flyVelocity;        // its speed right now (SmoothDamp uses it)
    private float side = 1f;            // 1 = sword on the left, -1 = sword on the right
    private float trailTimer;
    private float eyeBrightness;        // the normal light of its eyes
    private ParticleSystem warningSmoke;

    // Angry = half of its health is gone
    private bool Angry => health.hits <= maxHits / 2;

    private void Start()
    {
        player = FindFirstObjectByType<PlayerHealth>();
        health = GetComponent<EnemyHealth>();
        col = GetComponent<Collider2D>();
        cam = Camera.main.GetComponent<CameraFollow>();
        maxHits = health.hits;
        eyeBrightness = eyeLight.intensity;
        sr = GetComponent<SpriteRenderer>();
        halfHeight = sr.bounds.extents.y;

        // Stand exactly on the floor
        RaycastHit2D floor = Physics2D.Raycast(transform.position, Vector2.down, 8f, groundLayer);
        floorY = floor.collider != null ? floor.point.y : transform.position.y - halfHeight;
        home = new Vector3(transform.position.x, floorY + halfHeight, 0f);

        leftEdge = FindEdge(-1f);
        rightEdge = FindEdge(1f);

        healthBar.transform.SetParent(null);     // so it doesn't move with the boss

        // The boss opens its own portal when it dies, so hide any other one in the level
        LevelGoal goal = FindFirstObjectByType<LevelGoal>();
        if (goal != null)
            goal.gameObject.SetActive(false);

        Sleep();
    }

    // Checks the floor step by step until it ends
    private float FindEdge(float direction)
    {
        float x = home.x;
        while (Mathf.Abs(x - home.x) < 60f &&
               Physics2D.Raycast(new Vector2(x + direction * 0.5f, floorY + 0.5f), Vector2.down, 1f, groundLayer))
            x += direction * 0.5f;
        return x;
    }

    // The closest x to the player where it's still above the platform
    private float AbovePlatform(float x)
    {
        return Mathf.Clamp(x, leftEdge + 1.5f, rightEdge - 1.5f);
    }

    private void Update()
    {
        // Wake up when the player comes close
        if (!fighting && !player.IsDead && Vector2.Distance(home, player.transform.position) < wakeRange)
        {
            fighting = true;
            StartCoroutine(Fight());
        }

        // The player died: stop, and wait for him to come back. The damage it took stays.
        if (fighting && player.IsDead && health.hits > 0)
        {
            StopAllCoroutines();
            StopBigSlam();
            StartCoroutine(GoHome());
        }

        healthFill.fillAmount = Mathf.MoveTowards(healthFill.fillAmount, (float)health.hits / maxHits, Time.deltaTime);
    }

    // Back to being a normal statue
    private void Sleep()
    {
        fighting = false;
        health.shielded = true;                  // can't be hit
        col.enabled = false;                     // can't hurt
        transform.position = home;
        transform.localScale = Vector3.one;
        transform.rotation = Quaternion.identity;
        smoke.Stop();
        eyes.SetActive(false);
        healthBar.SetActive(false);
    }

    private IEnumerator GoHome()
    {
        col.enabled = false;
        while (player.IsDead) yield return null;
        Sleep();
    }

    // ---------- The fight ----------

    private IEnumerator Fight()
    {
        yield return WakeUp();

        int slams = 0;
        while (true)                             // until Die() stops it
        {
            int every = Angry ? bigSlamEvery - 1 : bigSlamEvery;
            yield return Slam((slams + 1) % every == 0);          // true = big slam
            yield return Stuck();

            slams++;
            if (slams % 2 == 0)                  // souls after every second slam
                yield return SendSouls();
        }
    }

    private IEnumerator WakeUp()
    {
        eyes.SetActive(true);
        healthBar.SetActive(true);
        cam.Shake(1.2f, 0.08f);
        if (AudioManager.instance != null)
            AudioManager.instance.PlayRise();    // SOUND: it comes alive

        for (float t = 0f; t < 1.2f; t += Time.deltaTime)
        {
            float size = Mathf.Lerp(1f, bigScale, t / 1.2f);      // grow slowly
            transform.localScale = new Vector3(size, size, 1f);
            transform.position = new Vector3(home.x + Random.Range(-0.06f, 0.06f), floorY + halfHeight * size, 0f);
            yield return null;
        }
        transform.localScale = new Vector3(bigScale, bigScale, 1f);
        side = 1f;
        flyVelocity = Vector3.zero;
    }

    private IEnumerator Slam(bool big)
    {
        float standY = floorY + halfHeight * bigScale;            // its middle when it stands on the floor
        eyes.SetActive(true);
        health.shielded = true;
        smoke.Play();

        // 1. Chase the player over the whole platform. If he is still far away, keep going a bit longer
        float chaseTime = Angry ? followTime * 0.6f : followTime;
        float distance = 0f;
        for (float t = 0f; t < chaseTime || (distance > 1.5f && t < chaseTime + 3f); t += Time.deltaTime)
        {
            float x = AbovePlatform(player.transform.position.x);
            distance = Mathf.Abs(x - transform.position.x);
            FlyTo(new Vector3(x, standY + flyHeight, 0f));
            yield return null;
        }

        // 2. Warning: stop, rise a little, lift the sword and shake. It won't follow anymore, so move away!
        Vector3 spot = transform.position;
        float startAngle = Angle();
        float seconds = big ? bigWarningTime : warningTime;
        if (big) WarnBigSlam();
        for (float t = 0f; t < seconds; t += Time.deltaTime)
        {
            float done = Mathf.SmoothStep(0f, 1f, t / seconds);              // 0 -> 1
            transform.position = spot + new Vector3(Random.Range(-0.08f, 0.08f), done * 0.8f, 0f);
            if (big)                                              // its eyes blink, very bright
                eyeLight.intensity = Mathf.Repeat(t, 0.3f) < 0.15f ? eyeBrightness * 4f : 0f;
            SetAngle(Mathf.Lerp(startAngle, -raiseAngle * side, done));
            yield return null;
        }
        smoke.Stop();
        StopBigSlam();

        // 3. Crash down. The only moment it can hurt by touching
        if (AudioManager.instance != null)
            AudioManager.instance.PlayGhostAttack();              // SOUND: swoosh
        col.enabled = true;
        while (transform.position.y > standY)
        {
            float y = Mathf.MoveTowards(transform.position.y, standY, fallSpeed * Time.deltaTime);
            transform.position = new Vector3(spot.x, y, 0f);
            SetAngle(Mathf.MoveTowards(Angle(), 6f * side, 250f * Time.deltaTime));   // swing the sword down
            LeaveTrail(0.02f);
            yield return null;
        }

        // 4. Hit the ground
        SetAngle(6f * side);                                      // stays a bit bent over while it's stuck
        dust.Play();
        cam.Shake(0.3f, 0.25f);
        if (AudioManager.instance != null)
            AudioManager.instance.PlayKill();                     // SOUND: crash
        if (big)
        {
            // The smoke rolls to both ends of the platform. Jump over it!
            cam.Shake(0.5f, 0.35f);
            Vector3 ground = new Vector3(transform.position.x, floorY, 0f);
            Instantiate(wave, ground, Quaternion.identity).Go(-1f, leftEdge);
            Instantiate(wave, ground, Quaternion.identity).Go(1f, rightEdge);
        }
        yield return new WaitForSeconds(0.1f);
        col.enabled = false;
    }

    // Everything that says "a big slam is coming"
    private void WarnBigSlam()
    {
        charge.Play();
        cam.Shake(bigWarningTime, 0.05f);
        if (AudioManager.instance != null)
            AudioManager.instance.PlayRise();                     // SOUND: warning

        // Thin smoke on the whole platform
        Vector3 middle = new Vector3((leftEdge + rightEdge) / 2f, floorY, 0f);
        warningSmoke = Instantiate(groundSmoke, middle, Quaternion.identity);
        float width = rightEdge - leftEdge;
        ParticleSystem.ShapeModule shape = warningSmoke.shape;
        shape.scale = new Vector3(width, 0.1f, 0f);
        ParticleSystem.EmissionModule emission = warningSmoke.emission;
        emission.rateOverTime = width * 12f;                       // wide platform = more smoke
        warningSmoke.Play();
    }

    private void StopBigSlam()
    {
        charge.Stop();
        eyeLight.intensity = eyeBrightness;
        if (warningSmoke != null)
        {
            warningSmoke.Stop();
            Destroy(warningSmoke.gameObject, 2f);
        }
    }

    private IEnumerator Stuck()
    {
        eyes.SetActive(false);                                    // eyes off = hit it now
        health.shielded = false;
        yield return new WaitForSeconds(stuckTime);
        health.shielded = true;
        eyes.SetActive(true);
    }

    private IEnumerator SendSouls()
    {
        smoke.Play();
        int count = Angry ? souls + 1 : souls;
        for (int i = 0; i < count; i++)
        {
            yield return FollowBeside(0.8f);
            Vector3 side = new Vector3(i % 2 == 0 ? -2.5f : 2.5f, 0f, 0f);
            CursedSoul soul = Instantiate(cursedSoul, transform.position + side, Quaternion.identity);
            soul.wakeRange = 100f;                                // chases right away
        }
        yield return FollowBeside(1.2f);
    }

    // Fly next to the player for some seconds, not right above him
    private IEnumerator FollowBeside(float seconds)
    {
        float standY = floorY + halfHeight * bigScale;
        for (float t = 0f; t < seconds; t += Time.deltaTime)
        {
            float beside = transform.position.x > player.transform.position.x ? 4f : -4f;
            FlyTo(new Vector3(AbovePlatform(player.transform.position.x + beside), standY + flyHeight, 0f));
            yield return null;
        }
    }

    // ---------- Flying ----------

    // Fly smoothly toward a point: bob up and down, lean into the movement, leave shadow copies when fast
    private void FlyTo(Vector3 target)
    {
        target.y += Mathf.Sin(Time.time * 3f) * bobHeight;        // Sin goes smoothly between -1 and 1
        transform.position = Vector3.SmoothDamp(transform.position, target, ref flyVelocity, 0.25f, flySpeed);

        // Turn so the sword is on the player's side (not when he's right below, or it would flicker)
        float toPlayer = player.transform.position.x - transform.position.x;
        if (Mathf.Abs(toPlayer) > 0.7f)
            side = toPlayer > 0f ? -1f : 1f;
        transform.localScale = new Vector3(bigScale * side, bigScale, 1f);

        // Faster sideways = leans more
        SetAngle(Mathf.Lerp(Angle(), -flyVelocity.x * leanAmount, 8f * Time.deltaTime));

        if (flyVelocity.magnitude > 4f)
            LeaveTrail(0.07f);
    }

    // The lean, from -180 to 180 degrees
    private float Angle()
    {
        return Mathf.DeltaAngle(0f, transform.eulerAngles.z);
    }

    private void SetAngle(float angle)
    {
        transform.rotation = Quaternion.Euler(0f, 0f, angle);
    }

    // Leaves a see-through copy behind every few moments, like the player's dash. Afterimage (in DashTrail.cs) fades it.
    private void LeaveTrail(float every)
    {
        trailTimer -= Time.deltaTime;
        if (trailTimer > 0f) return;
        trailTimer = every;

        GameObject copy = new GameObject("Boss Afterimage");
        copy.transform.SetPositionAndRotation(transform.position, transform.rotation);
        copy.transform.localScale = transform.localScale;

        SpriteRenderer copySr = copy.AddComponent<SpriteRenderer>();
        copySr.sprite = shadowSprite;
        copySr.sharedMaterial = sr.sharedMaterial;
        copySr.sortingOrder = sr.sortingOrder - 1;
        copySr.color = trailColor;
        copy.AddComponent<Afterimage>();
    }

    // ---------- The end ----------

    // EnemyHealth calls this at 0 hits
    public void Die()
    {
        StopAllCoroutines();
        health.shielded = true;
        col.enabled = false;
        StartCoroutine(FallApart());
    }

    private IEnumerator FallApart()
    {
        // Its cursed souls die with it
        foreach (CursedSoul soul in FindObjectsByType<CursedSoul>(FindObjectsSortMode.None))
            Destroy(soul.gameObject);
        foreach (SmokeWave smokeWave in FindObjectsByType<SmokeWave>(FindObjectsSortMode.None))
            smokeWave.Stop();

        healthBar.SetActive(false);
        smoke.Stop();
        Vector3 spot = transform.position;

        // 1. The cracks spread, light comes out and it shakes more and more
        innerLight.gameObject.SetActive(true);
        for (int i = 0; i < cracks.Length; i++)
        {
            cracks[i].SetActive(true);
            cam.Shake(0.2f, 0.08f);
            if (AudioManager.instance != null)
                AudioManager.instance.PlayLand();                 // SOUND: stone crack

            for (float t = 0f; t < 0.6f; t += Time.deltaTime)
            {
                eyes.SetActive(Random.value > 0.5f);              // the eyes flicker
                innerLight.intensity = (i + t / 0.6f) * 1.5f;     // brighter and brighter
                transform.position = spot + Vector3.right * Random.Range(-0.03f, 0.03f) * (i + 1);
                yield return null;
            }
        }

        // 2. It breaks: hide the statue and drop the stones
        GameObject stones = Instantiate(pieces, spot, transform.rotation);
        stones.transform.localScale = transform.localScale;
        foreach (Rigidbody2D stone in stones.GetComponentsInChildren<Rigidbody2D>())
        {
            stone.linearVelocity = new Vector2(Random.Range(-2.5f, 2.5f), Random.Range(0f, 3f));
            stone.angularVelocity = Random.Range(-150f, 150f);
        }
        sr.enabled = false;
        eyes.SetActive(false);
        foreach (GameObject crack in cracks)
            crack.SetActive(false);
        dust.Play();
        cam.Shake(0.4f, 0.2f);
        if (AudioManager.instance != null)
            AudioManager.instance.PlayKill();                     // SOUND: it breaks

        // 3. The portal starts to open in the middle of the stones
        Vector3 portalSpot = new Vector3(spot.x, floorY + 3f, 0f);
        GameObject opened = Instantiate(portal, portalSpot, Quaternion.identity);
        Collider2D portalTrigger = opened.GetComponent<Collider2D>();
        portalTrigger.enabled = false;                            // can't enter yet, so the scene isn't cut short
        Vector3 fullSize = opened.transform.localScale;

        // 4. The trapped souls float up, one by one, while the light goes out
        for (int i = 0; i < freedSouls; i++)
        {
            Vector3 near = spot + new Vector3(Random.Range(-1.3f, 1.3f), Random.Range(-1.8f, 0.8f), 0f);
            Instantiate(freedSoul, near, Quaternion.identity);
            if (i == 0 && AudioManager.instance != null)
                AudioManager.instance.PlayCollect();              // SOUND: souls are free

            for (float t = 0f; t < 0.25f; t += Time.deltaTime)
            {
                innerLight.intensity = Mathf.MoveTowards(innerLight.intensity, 0f, 2.5f * Time.deltaTime);
                float open = (i + t / 0.25f) / freedSouls;        // 0 -> 1 while the souls come out
                opened.transform.localScale = fullSize * Mathf.SmoothStep(0f, 1f, open);
                yield return null;
            }
        }

        // 5. A quiet moment, then the player can walk in
        opened.transform.localScale = fullSize;
        yield return new WaitForSeconds(0.7f);
        portalTrigger.enabled = true;

        Destroy(healthBar);
        Destroy(gameObject);
    }
}

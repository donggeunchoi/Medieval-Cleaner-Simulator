using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// 마구간 실습에서 쓰다듬고, 닦고, 빗고, 발굽을 파고, 먹이를 나르고, 손짓하는 동작. 손이 닿으면 망아지의 반응을 부른다.
// 안아 든 건초와 양동이는 걷는 동안에도 보여야 하므로 PracticeTools가 도구를 정한 뒤에 손에 붙인다.
[DefaultExecutionOrder(50)]
public sealed class StableMotions : PracticeMotions
{
    [SerializeField] private Transform brush;
    [SerializeField] private Transform comb;
    [SerializeField] private Transform pick;
    [SerializeField] private Transform hay;
    [SerializeField] private Transform bucket;
    [SerializeField] private Transform hayLeftGrip;
    [SerializeField] private Transform hayRightGrip;
    [SerializeField] private Transform bucketHandle;
    // 물을 부을 때는 양동이 옆을 잡는다
    [SerializeField] private Transform bucketRightGrip;
    [SerializeField] private Transform bucketLip;
    [SerializeField] private ParticleSystem crumbs;
    [SerializeField] private ParticleSystem water;
    [SerializeField, Min(0f)] private float dropsPerSecond = 120f;
    // 양동이 입구에서 여물통까지 이어지는 물줄기
    [SerializeField] private WaterStream stream;
    // 도구 원점에서 빗살과 갈고리 끝까지의 거리
    [SerializeField, Min(0f)] private float combLength = 0.195f;
    [SerializeField, Min(0f)] private float pickLength = 0.199f;

    private const float StrokeCount = 3f;
    private const float CombStrokes = 4f;
    // 마우스를 1도 움직일 때 갈고리 끝이 가는 거리와, 발바닥 가운데에서 벗어날 수 있는 거리
    private const float ScrapePerDegree = 0.0043f;
    private const float ScrapeLimit = 0.06f;
    // 긁지 않을 때는 발바닥에서 뗀다
    private const float PickLift = 0.025f;
    private const float PickLiftSpeed = 0.2f;
    private const float PickDepth = 0.008f;
    private const float CrumbDistance = 0.02f;
    private const float ScrapedCrumb = 0.006f;
    private const float RaisedShare = 0.98f;
    // 갈고리를 쥔 손은 화면 오른쪽 아래에 둔다
    private static readonly Vector3 PickHand = new Vector3(0.15f, -0.14f, 0.24f);
    private const float FollowTime = 0.3f;
    // 팔을 다 뻗어 손바닥을 대는 거리
    private const float PalmReach = 0.72f;
    // 말솔은 두꺼워 몸의 굴곡에 파묻히지 않게 띄운다
    private const float BrushGap = 0.1f;
    // 소매 끝이 드러나지 않게 가까운 앞쪽에 댄다
    private const float NearReach = 0.8f;
    // 양동이가 물줄기를 가리지 않게 화면 왼쪽으로 돌려 기울인다
    private const float PourTurn = 80f;
    private const float LiftSeconds = 0.35f;
    private const float LiftDrop = 0.4f;
    private const float PourTilt = -104f;
    private const float PourShare = 0.25f;
    private const float WaterSpread = 0.1f;
    // 물이 떨어지는 곳에서 양동이 입구까지의 높이와 오른쪽 거리
    private const float LipHeight = 0.42f;
    private const float LipSide = 0.36f;
    private const float PourArmSize = 1.1f;
    // 붓기 전 물이 숨어 있는 깊이
    private const float EmptyDepth = 0.25f;
    private const float SplashSpeed = 0.45f;
    private const float SplashSeconds = 0.25f;
    // 물줄기 곁에서 튀는 방울
    private const float DropSize = 0.011f;
    private const float StreamEdge = 0.08f;
    private const float CarryReach = 0.85f;
    // 붓는 동안은 몸 가까이 낮게 들어야 소매 끝이 드러나지 않는다
    private const float PourReach = 0.78f;
    // 양동이 바닥에서 손잡이까지의 높이
    private const float HandleHeight = 0.42f;
    private static readonly Vector3 StopHand = new Vector3(0.14f, -0.06f, 0.56f);
    private static readonly Vector3 CallHand = new Vector3(0.14f, -0.14f, 0.54f);
    // 쓰다듬을 때 손끝은 팔이 뻗는 왼쪽 위를 향한다
    private static readonly Vector3 PetFingers = new Vector3(-0.6f, 0.8f, 0.3f);

    private StableFoal foal;
    // 안고 걷는 건초나 양동이
    private Transform carried;
    private float carryTime;
    private bool pouring;
    // 여물통에 차오르는 물과 다 찼을 때의 자리
    private Transform trough;
    private Renderer level;
    private Vector3 fullLevel;
    // 시점이 발 앞에 있는 동안 들고 있을 발
    private PracticeTarget hoof;
    private Vector2 scrapeAt;
    // 지난 프레임에 갈고리 끝이 닿은 곳. 발을 따라가도록 흙을 기준으로 기억한다
    private Vector3 scraped;
    private bool scraping;
    private float pickLift;
    private float crumbled;
    private Vector3 palmInto = Vector3.forward;
    private Vector3 palmFingers = Vector3.up;

    private void Awake()
    {
        Remember(brush, comb, pick, hay, bucket);
    }

    internal override void Open(IReadOnlyList<PracticeTarget> _targets)
    {
        // 다른 직업의 실습에는 망아지가 없다
        foal = _targets.Select(_target => _target.GetComponentInParent<StableFoal>()).FirstOrDefault(_foal => _foal != null);
        if (foal != null)
        {
            foal.Open(hands.transform);
        }
    }

    internal override void Close()
    {
        foal = null;
        hoof = null;
        trough = null;
        stream.Hide();
        Carry(null);
    }

    internal override bool Plays(EPracticeWork _work)
    {
        switch (_work)
        {
            case EPracticeWork.CalmFoal:
            case EPracticeWork.CleanCoat:
            case EPracticeWork.GroomCoat:
            case EPracticeWork.PickHoof:
            case EPracticeWork.FeedFoal:
            case EPracticeWork.CallFoal:
            case EPracticeWork.LiftHay:
            case EPracticeWork.LiftBucket:
            case EPracticeWork.PourBucket:
            case EPracticeWork.HoldFoal:
            {
                return true;
            }
            default:
            {
                return false;
            }
        }
    }

    protected override Transform Model(EPracticeWork _work)
    {
        switch (_work)
        {
            case EPracticeWork.CleanCoat:
            {
                return brush;
            }
            case EPracticeWork.GroomCoat:
            {
                return comb;
            }
            case EPracticeWork.PickHoof:
            {
                return pick;
            }
            case EPracticeWork.FeedFoal:
            {
                return hay;
            }
            case EPracticeWork.PourBucket:
            {
                return bucket;
            }
            default:
            {
                return null;
            }
        }
    }

    protected override float FollowSeconds(EPracticeWork _work)
    {
        return FollowTime;
    }

    // 이미 안고 있는 것은 아래에서 다시 꺼내지 않는다
    internal override void Draw(EPracticeWork _work)
    {
        base.Draw(_work);
        if (carried != null && Model(_work) == carried)
        {
            carried.SetLocalPositionAndRotation(rests[carried].position, rests[carried].rotation);
        }
    }

    internal override void Stow()
    {
        base.Stow();
        pouring = false;
        stream.Hide();
    }

    protected override void Leave()
    {
        base.Leave();
        StopPouring();
    }

    protected override void Pause()
    {
        StopPouring();
    }

    private void StopPouring()
    {
        pouring = false;
        stream.Hide();
    }

    protected override void Perform(float _progress, float _delta)
    {
        switch (work)
        {
            case EPracticeWork.CalmFoal:
            {
                foal.Soothe(_progress);
                Stroke(target.transform.position, new Vector3(0.03f, -0.055f, 0f), _progress, _delta);
                break;
            }
            case EPracticeWork.CleanCoat:
            {
                foal.Attend(target.transform.position);
                Scrub(brush, 0f, BrushGap, crumbs, _progress, _delta);
                break;
            }
            case EPracticeWork.GroomCoat:
            {
                foal.Attend(target.transform.position);
                Groom(_progress, _delta);
                break;
            }
            case EPracticeWork.LiftHay:
            {
                Vector3 point = Clip(hands.transform.InverseTransformPoint(target.transform.position), PalmReach);
                Cup(point + Vector3.up * (0.06f * Ease(_progress)), _delta);
                break;
            }
            case EPracticeWork.LiftBucket:
            {
                Vector3 handle = Clip(hands.transform.InverseTransformPoint(target.transform.position + Vector3.up * HandleHeight), PalmReach);
                Clench(handle + Vector3.up * (0.04f * Ease(_progress)), _delta);
                break;
            }
            case EPracticeWork.FeedFoal:
            {
                Vector3 point = Clip(hands.transform.InverseTransformPoint(target.transform.position), CarryReach);
                Place(hay, Blend(rests[hay], new Pose(point, rests[hay].rotation), Ease(_progress)), _delta);
                break;
            }
            case EPracticeWork.PourBucket:
            {
                Pour(_progress, _delta);
                break;
            }
            case EPracticeWork.HoldFoal:
            {
                // 손바닥을 앞으로 세워 멈추라고 한다
                OpenHand(StopHand + Vector3.forward * (0.03f * Mathf.Sin(_progress * Mathf.PI)), Vector3.forward, new Vector3(-0.12f, 1f, 0.1f), false, _delta);
                break;
            }
            case EPracticeWork.CallFoal:
            {
                // 손바닥을 위로 펴고 손끝을 두 번 당긴다
                float beckon = 0.5f - 0.5f * Mathf.Cos(_progress * 2f * 2f * Mathf.PI);
                Quaternion curl = Quaternion.AngleAxis(-55f * beckon, Vector3.right);
                OpenHand(CallHand + Vector3.back * (0.04f * beckon), curl * new Vector3(-0.35f, 1f, -0.2f), curl * new Vector3(-0.2f, 0.15f, 1f), beckon > 0.6f, _delta);
                break;
            }
        }
    }

    protected override void Follow(float _amount, float _delta)
    {
        if (Model(work) == null && carried == null)
        {
            Withdraw(_delta);
        }
    }

    // 건초와 양동이만 두 손이나 주먹으로 다루고, 나머지 빈손 동작은 손바닥을 편 채 거둔다
    protected override void Withdraw(float _delta)
    {
        switch (work)
        {
            case EPracticeWork.LiftHay:
            {
                Cup(HandsAway, _delta);
                break;
            }
            case EPracticeWork.LiftBucket:
            {
                Clench(HandsAway, _delta);
                break;
            }
            default:
            {
                OpenHand(HandsAway, palmInto, palmFingers, false, _delta);
                break;
            }
        }
    }

    internal override void Complete(EPracticeWork _work, PracticeTarget _target, GameObject _before, GameObject _after)
    {
        base.Complete(_work, _target, _before, _after);
        switch (_work)
        {
            case EPracticeWork.CleanCoat:
            {
                Burst(crumbs, _before.transform.position, 10);
                break;
            }
            case EPracticeWork.GroomCoat:
            {
                foal.Swish();
                break;
            }
            case EPracticeWork.LiftHay:
            {
                Carry(hay);
                break;
            }
            case EPracticeWork.LiftBucket:
            {
                Carry(bucket);
                break;
            }
            case EPracticeWork.PourBucket:
            {
                Fill(_after.transform, 1f);
                trough = null;
                Carry(null);
                break;
            }
            case EPracticeWork.FeedFoal:
            {
                Carry(null);
                break;
            }
        }
    }

    private void LateUpdate()
    {
        // 다 긁어낸 발은 시점이 물러난 뒤에 내린다
        if (hoof != null)
        {
            foal.Raise(hoof);
            if (!hands.Assembly.Active)
            {
                hoof = null;
            }
        }
        if (carried == null)
        {
            return;
        }
        carryTime = Mathf.Min(carryTime + Time.deltaTime, LiftSeconds);
        // 작업하는 동안의 자세는 Perform이 정한다
        if (phase != EPhase.Work || Model(work) != carried)
        {
            // 여물통에서 눈을 돌려도 물이 그친다
            StopPouring();
            Pose rest = rests[carried];
            Vector3 drop = Vector3.down * (LiftDrop * (1f - EaseOut(carryTime / LiftSeconds)));
            Pose now = new Pose(carried.localPosition, carried.localRotation);
            Pose shown = carryTime < LiftSeconds ? new Pose(rest.position + drop, rest.rotation) : Blend(now, rest, 1f - Mathf.Exp(-12f * Time.deltaTime));
            carried.SetLocalPositionAndRotation(shown.position, shown.rotation);
        }
        if (carried == hay)
        {
            hands.Arms.Hold(hayRightGrip);
            hands.Arms.HoldLeft(hayLeftGrip);
        }
        else if (pouring)
        {
            hands.Arms.Hold(bucketRightGrip, PourArmSize);
        }
        else
        {
            hands.Arms.Hold(bucketHandle);
        }
    }

    private void Carry(Transform _load)
    {
        if (carried != null)
        {
            carried.gameObject.SetActive(false);
            hands.Arms.Release();
        }
        carried = _load;
        carryTime = 0f;
        pouring = false;
        if (carried != null)
        {
            hands.Arms.Release();
            carried.gameObject.SetActive(true);
            carried.localPosition = rests[carried].position + Vector3.down * LiftDrop;
        }
    }

    // 손바닥을 털에 대고 결을 따라 쓸어내린다. 되돌아올 때는 살짝 뗀다
    private void Stroke(Vector3 _point, Vector3 _along, float _progress, float _delta)
    {
        float turn = _progress * StrokeCount * 2f * Mathf.PI;
        Vector3 point = Clip(hands.transform.InverseTransformPoint(_point), PalmReach);
        Vector3 into = point.normalized;
        Vector3 fingers = Vector3.ProjectOnPlane(PetFingers, into).normalized;
        float lift = 0.03f * Mathf.Max(0f, -Mathf.Sin(turn));
        // 표식은 손목 쪽이라 손가락까지 털에 닿게 조금 물린다
        OpenHand(point - fingers * 0.06f - _along * Mathf.Cos(turn) - into * (0.03f + lift), into, fingers, false, _delta);
    }

    private void OpenHand(Vector3 _center, Vector3 _into, Vector3 _fingers, bool _curled, float _delta)
    {
        palmInto = _into;
        palmFingers = _fingers;
        base.Palm(_center, _into, _fingers, _curled, _delta);
    }

    // 빗살 끝을 엉킨 털에 넣고 아래로 여러 번 빗어 내린다
    private void Groom(float _progress, float _delta)
    {
        float part = Mathf.Repeat(_progress * CombStrokes, 1f);
        float down = Ease(part / 0.7f);
        float back = Ease((part - 0.7f) / 0.3f);
        float height = Mathf.Lerp(Mathf.Lerp(0.03f, -0.11f, down), 0.03f, back);
        float away = 0.05f * Mathf.Sin(back * Mathf.PI);
        Place(comb, Reach(comb, target.Before.transform.position, combLength, new Vector3(0f, height, -away), new Vector3(0.1f, -0.02f, 0.16f), NearReach), _delta);
        Shrink(target.Before, _progress);
        for (int i = 1; i <= CombStrokes; i++)
        {
            if (Reached((i - 0.5f) / CombStrokes, _progress))
            {
                Burst(crumbs, target.Before.transform.position, 3);
            }
        }
    }

    // 발 앞에 붙어 갈고리 끝을 마우스로 옮긴다. 누르고 있는 동안 지나간 자리의 흙과 돌이 떨어진다
    internal override float Scrape(EPracticeWork _work, PracticeTarget _target, Vector2 _hand, bool _pressed, float _delta)
    {
        if (Join(_work, _target))
        {
            scrapeAt = Vector2.zero;
            scraping = false;
            pickLift = PickLift;
        }
        hoof = _target;
        foal.Raise(_target);
        HoofDirt dirt = _target.Before.GetComponent<HoofDirt>();
        if (!hands.Assembly.Arrived || foal.Raised(_target) < RaisedShare)
        {
            scraping = false;
            Place(pick, rests[pick], _delta);
            return Mathf.Min(dirt.Share, 0.99f);
        }
        scrapeAt = Vector2.ClampMagnitude(scrapeAt + _hand * ScrapePerDegree, ScrapeLimit);
        Transform eyes = hands.transform;
        Vector3 middle = dirt.transform.position;
        Vector3 point = middle + eyes.right * scrapeAt.x + eyes.up * scrapeAt.y;
        point -= eyes.forward * (Vector3.Dot(point - middle, dirt.Normal) / Vector3.Dot(eyes.forward, dirt.Normal));
        // 말이 숨 쉬며 움직인 것은 긁은 것으로 치지 않는다
        if (_pressed && scraping && _hand != Vector2.zero)
        {
            Vector3 last = dirt.transform.TransformPoint(scraped);
            crumbled += Vector3.Distance(last, point);
            if (dirt.Scrape(last, point) || crumbled >= CrumbDistance)
            {
                crumbled = 0f;
                // 눈앞이라 작은 부스러기만 튄다
                crumbs.transform.position = point;
                crumbs.Emit(new ParticleSystem.EmitParams { startSize = ScrapedCrumb }, 3);
            }
        }
        scraped = dirt.transform.InverseTransformPoint(point);
        scraping = _pressed;
        pickLift = Mathf.MoveTowards(pickLift, _pressed ? 0f : PickLift, PickLiftSpeed * _delta);
        Vector3 tip = eyes.InverseTransformPoint(point + dirt.Normal * (PickDepth + pickLift));
        Vector3 along = (tip - PickHand).normalized;
        Quaternion rest = rests[pick].rotation;
        Place(pick, new Pose(tip - along * pickLength, Quaternion.FromToRotation(rest * Vector3.forward, along) * rest), _delta);
        return dirt.IsClean ? 1f : Mathf.Min(dirt.Share, 0.99f);
    }

    // 양동이를 옆으로 기울여 입구에서 여물통까지 물줄기를 잇는다. 부은 만큼 물이 차오른다
    private void Pour(float _progress, float _delta)
    {
        pouring = true;
        float tilt = Ease(_progress / PourShare);
        Transform eyes = hands.transform;
        Quaternion facing = Quaternion.Euler(0f, eyes.eulerAngles.y, 0f);
        Quaternion turn = facing * Quaternion.Euler(0f, PourTurn * tilt, 0f) * Quaternion.Euler(PourTilt * tilt, 0f, 0f);
        Vector3 lip = target.transform.position + Vector3.up * LipHeight + facing * Vector3.right * LipSide;
        // 오른손으로 잡은 쪽이 가까이 오도록 표식의 맞은편 입구로 붓는다
        Vector3 mouth = bucket.InverseTransformPoint(bucketLip.position);
        mouth.z = -mouth.z;
        Vector3 origin = Clip(eyes.InverseTransformPoint(lip - turn * mouth), PourReach);
        Place(bucket, Blend(rests[bucket], new Pose(origin, Quaternion.Inverse(eyes.rotation) * turn), tilt), _delta);
        float poured = Mathf.Clamp01((_progress - PourShare) / (1f - PourShare));
        if (poured <= 0f)
        {
            stream.Hide();
            return;
        }
        Fill(target.After.transform, poured);
        Vector3 surface = target.transform.position;
        surface.y = level.bounds.max.y;
        // 붓기 시작할 때는 물줄기 끝이 내려오고, 끝날 때는 가늘어진다
        float reached = Mathf.Clamp01(poured / StreamEdge);
        Vector3 start = bucket.TransformPoint(mouth);
        stream.Show(start, surface, reached, Mathf.Clamp01((1f - poured) / StreamEdge));
        if (reached < 1f)
        {
            return;
        }
        Vector2 spread = Random.insideUnitCircle * WaterSpread;
        Drip(water, start, 0.02f, surface + new Vector3(spread.x, 0f, spread.y), dropsPerSecond, _delta, DropSize);
        Vector3 splash = new Vector3(Random.Range(-1f, 1f), 1.6f, Random.Range(-1f, 1f)) * SplashSpeed;
        water.Emit(new ParticleSystem.EmitParams { position = surface, velocity = splash, startLifetime = SplashSeconds, startSize = DropSize }, 1);
    }

    private void Fill(Transform _water, float _share)
    {
        if (trough != _water)
        {
            trough = _water;
            level = _water.GetComponentInChildren<Renderer>(true);
            fullLevel = _water.localPosition;
            _water.gameObject.SetActive(true);
        }
        _water.localPosition = fullLevel + Vector3.down * (EmptyDepth * (1f - _share));
    }
}

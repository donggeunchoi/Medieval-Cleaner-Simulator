using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// 대장장이 실습에서 녹을 벗기고, 집게로 옮기고, 풀무를 누르고, 두드리고, 담그고, 가는 동작.
// 집게나 손에 든 날은 걷는 동안에도 보여야 하므로 PracticeTools가 도구를 정한 뒤에 손에 붙인다.
[DefaultExecutionOrder(50)]
public sealed class ForgeMotions : PracticeMotions
{
    [SerializeField] private Transform brush;
    [SerializeField] private Transform tongs;
    [SerializeField] private Transform tongsGrip;
    [SerializeField] private Transform hammer;
    // 집게가 문 날. 옮기는 동작 중에는 실습장의 날로 바꿔 보여 준다
    [SerializeField] private SkinnedMeshRenderer pinched;
    // 두 손으로 든 날
    [SerializeField] private Transform blade;
    [SerializeField] private SkinnedMeshRenderer bladeLook;
    [SerializeField] private Transform bladeLeftGrip;
    [SerializeField] private Transform bladeRightGrip;
    // 갈 때 날에서 숫돌 손잡이로 옮겨 가는 오른손
    [SerializeField] private Transform crankHand;
    // 손잡이가 어디에 있든 팔이 화면 밖의 어깨에서 뻗어 나온다. 카메라 기준 위치다
    [SerializeField] private Vector3 crankShoulder = new Vector3(0.35f, -0.75f, 0f);
    [SerializeField] private float crankRoll = 16f;
    [SerializeField, Min(1f)] private float crankArmSize = 1.45f;
    // 갈 때 슴베 끝으로 옮겨 쥐는 왼손
    [SerializeField] private Transform bladeEndGrip;
    [SerializeField] private Transform guideHand;
    [SerializeField] private ParticleSystem crumbs;
    [SerializeField, Min(0f)] private float brushHead = 0.1f;
    [SerializeField, Min(0f)] private float brushGap = 0.05f;
    [SerializeField, Min(0f)] private float hammerHead = 0.17f;
    [SerializeField, Min(0f)] private float hammerFace = 0.07f;
    // 집게 원점에서 무는 끝까지
    [SerializeField, Min(0f)] private float tongsLength = 0.3f;
    // 날에서 집게가 무는 자리
    [SerializeField] private Vector3 tang = new Vector3(-0.3f, 0f, 0f);
    // 날을 문 채 걸을 때의 집게 자세
    [SerializeField] private Vector3 carryPosition = new Vector3(0.3f, -0.3f, 0.42f);
    [SerializeField] private Vector3 carryAngles = new Vector3(-8f, -38f, 0f);
    // 집게에 물린 날의 방향
    [SerializeField] private Vector3 pinchAngles = new Vector3(0f, -90f, 0f);

    private const float FollowTime = 0.16f;
    private const float HandReach = 0.74f;
    // 집게가 날에 닿기까지의 몫
    private const float GraspShare = 0.4f;
    private const float CarryLift = 0.1f;
    private const float DipHeight = 0.3f;
    private const float PumpSeconds = 1.15f;
    private const float SparksPerSecond = 90f;
    private const float CrankSeconds = 0.25f;
    // 날의 가운데에서 숫돌에 닿는 곳까지, 날의 두께, 앞뒤로 미는 거리
    private const float GrindOffset = 0.1f;
    private const float BladeGap = 0.015f;
    private const float GrindSlide = 0.06f;
    private const float FlipAt = 0.45f;
    private const float FlipShare = 0.12f;
    // 솔이 1도 움직일 때 떨어지는 부스러기
    private const float CrumbsPerDegree = 0.8f;
    private const float OverSeconds = 0.3f;
    // 통에 담글 때 집게가 뻗는 거리와, 담글 수 있는 거리
    private const float DipReach = 1.7f;
    private const float DipDistance = 1.6f;
    // 멀리 뻗을수록 오른팔을 키워 소매 끝을 가린다
    private const float ArmGrowth = 1f;
    private const float UnderShare = 0.5f;
    private const float LevelShare = 0.45f;

    private ForgeStation station;
    private Pose emptyRest;
    private Pose carryRest;

    private GameObject hidden;
    private bool acting;
    private bool holding;
    private float pump;
    private float startHeat;
    // 날을 통 위로 옮긴 정도
    private float over;
    private float emission;
    // 오른손이 손잡이로 옮겨 간 정도
    private float cranking;

    private void Awake()
    {
        Remember(brush, tongs, hammer, blade);
        emptyRest = rests[tongs];
        carryRest = new Pose(carryPosition, Quaternion.Euler(carryAngles));
    }

    internal override void Open(IReadOnlyList<PracticeTarget> _targets)
    {
        // 다른 직업의 실습에는 대장간이 없다
        station = _targets.Select(_target => _target.GetComponentInParent<ForgeStation>()).FirstOrDefault(_station => _station != null);
    }

    internal override void Close()
    {
        station = null;
        Drop();
    }

    internal override bool Plays(EPracticeWork _work)
    {
        return _work == EPracticeWork.Heat || Model(_work) != null;
    }

    protected override Transform Model(EPracticeWork _work)
    {
        switch (_work)
        {
            case EPracticeWork.WireBrush:
            {
                return brush;
            }
            case EPracticeWork.LiftIron:
            case EPracticeWork.PlaceIron:
            case EPracticeWork.Quench:
            {
                return tongs;
            }
            case EPracticeWork.Strike:
            case EPracticeWork.DriveNail:
            {
                return hammer;
            }
            case EPracticeWork.Grind:
            {
                return blade;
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

    // 이미 들고 있는 것은 아래에서 다시 꺼내지 않는다
    internal override void Draw(EPracticeWork _work)
    {
        base.Draw(_work);
        Transform model = Model(_work);
        if (station != null && ((model == tongs && station.InTongs) || (model == blade && station.InHand)))
        {
            model.SetLocalPositionAndRotation(rests[model].position, rests[model].rotation);
        }
    }

    protected override void Begin(EPhase _previous, EPracticeWork _previousWork)
    {
        pump = 0f;
        over = 0f;
        startHeat = station.Piece.Temperature;
    }

    protected override void Leave()
    {
        base.Leave();
        // 옮기다 손을 놓으면 날은 있던 자리에 다시 보인다
        if (hidden != null)
        {
            hidden.SetActive(true);
        }
        hidden = null;
        acting = false;
        if (station != null)
        {
            station.Moving.gameObject.SetActive(false);
        }
    }

    protected override void Perform(float _progress, float _delta)
    {
        switch (work)
        {
            case EPracticeWork.LiftIron:
            {
                Hide(target.Before);
                Move(PoseOf(target.Before), _progress, _delta);
                break;
            }
            case EPracticeWork.PlaceIron:
            {
                Move(PoseOf(target.After), 1f - _progress, _delta);
                break;
            }
            case EPracticeWork.Heat:
            {
                Pump(_delta);
                break;
            }
            case EPracticeWork.DriveNail:
            {
                Hammer(hammer, hammerHead, hammerFace, station.Sparks, _progress, _delta);
                break;
            }
            case EPracticeWork.Grind:
            {
                Grind(_progress, _delta);
                break;
            }
        }
    }

    // 솔을 눕혀 마우스가 가리키는 곳에 대고 끈다
    internal override void Rub(EPracticeWork _work, Vector3 _point, float _stroke, float _delta)
    {
        Join(_work, null);
        Vector3 point = Touch(_point, out Vector3 into);
        Vector3 along = Vector3.ProjectOnPlane(new Vector3(-0.55f, 0.8f, 0f), into).normalized;
        Place(brush, new Pose(point - into * brushGap - along * brushHead, Quaternion.LookRotation(along, -into)), _delta);
        Stream(crumbs, _point, _stroke * CrumbsPerDegree);
    }

    internal override void Rubbed(PracticeTarget _target)
    {
        Burst(crumbs, _target.transform.position, 8);
    }

    internal override void Swing(EPracticeWork _work, PracticeTarget _target, float _raise, float _delta)
    {
        Join(_work, _target);
        Pound(hammer, _target.transform.position, Vector3.down, hammerHead, hammerFace, _raise, _delta);
    }

    internal override void Miss(EPracticeWork _work, PracticeTarget _target)
    {
        base.Miss(_work, _target);
        Burst(station.Sparks, _target.transform.position, 4);
    }

    protected override void Follow(float _amount, float _delta)
    {
        if (work == EPracticeWork.Strike)
        {
            // 쇠를 친 반동으로 조금 튀어 오른다
            Pound(hammer, target.transform.position, Vector3.down, hammerHead, hammerFace, 0.35f * EaseOut(_amount), _delta);
        }
    }

    internal override void Complete(EPracticeWork _work, PracticeTarget _target, GameObject _before, GameObject _after)
    {
        // 다 옮긴 날은 원래 자리에 되돌리지 않는다
        hidden = null;
        base.Complete(_work, _target, _before, _after);
        switch (_work)
        {
            case EPracticeWork.Strike:
            {
                Burst(station.Sparks, _target.transform.position, 34);
                break;
            }
            case EPracticeWork.PlaceIron:
            {
                // 찬 쇠를 화로에 넣을 때만 불티가 인다
                if (station.Piece.Temperature <= 0f)
                {
                    station.Puff();
                }
                break;
            }
        }
    }

    private void LateUpdate()
    {
        if (station == null)
        {
            return;
        }
        // 담그거나 옮기다 손을 놓으면 날을 제자리로 돌린다
        if (acting && phase != EPhase.Work)
        {
            Leave();
        }
        bool withTongs = station.InTongs;
        rests[tongs] = withTongs ? carryRest : emptyRest;
        pinched.gameObject.SetActive(withTongs && !acting);
        if (acting)
        {
            station.Dress(station.Moving);
        }
        if (withTongs)
        {
            Carry(tongs, tongsGrip, null);
            float far = Vector3.Distance(hands.transform.position, tongs.position + tongs.forward * tongsLength) - ToolReach;
            hands.Arms.Hold(tongsGrip, 1f + ArmGrowth * Mathf.Max(0f, far));
            station.Dress(pinched);
        }
        else if (station.InHand)
        {
            bool turning = phase == EPhase.Work && work == EPracticeWork.Grind;
            cranking = Mathf.MoveTowards(cranking, turning ? 1f : 0f, Time.deltaTime / CrankSeconds);
            Carry(blade, crankHand, guideHand);
            Reach(Ease(cranking));
            hands.Arms.Hold(crankHand, Mathf.Lerp(1f, crankArmSize, Ease(cranking)));
            hands.Arms.HoldLeft(guideHand);
            station.Dress(bladeLook);
        }
        else if (holding)
        {
            Drop();
        }
    }

    private void Carry(Transform _load, Transform _right, Transform _left)
    {
        holding = true;
        if (!_load.gameObject.activeSelf)
        {
            _load.gameObject.SetActive(true);
        }
        // 작업하는 동안의 자세는 Perform이 정한다
        if (phase != EPhase.Work || Model(work) != _load)
        {
            Pose now = new Pose(_load.localPosition, _load.localRotation);
            Pose shown = Blend(now, rests[_load], 1f - Mathf.Exp(-12f * Time.deltaTime));
            _load.SetLocalPositionAndRotation(shown.position, shown.rotation);
        }
        hands.Arms.Hold(_right);
        if (_left != null)
        {
            hands.Arms.HoldLeft(_left);
        }
    }

    private void Drop()
    {
        if (!holding)
        {
            return;
        }
        holding = false;
        pinched.gameObject.SetActive(false);
        blade.gameObject.SetActive(false);
        if (phase != EPhase.Work && phase != EPhase.Follow)
        {
            tongs.gameObject.SetActive(false);
            hands.Arms.Release();
        }
    }

    private void Hide(GameObject _share)
    {
        if (hidden == null)
        {
            hidden = _share;
            _share.SetActive(false);
        }
    }

    private static Pose PoseOf(GameObject _share)
    {
        return new Pose(_share.transform.position, _share.transform.rotation);
    }

    // _held가 0이면 빈 집게, GraspShare에서 날을 물고, 1이면 들어 올린 자세다. 내려놓을 때는 거꾸로 간다
    private void Move(Pose _place, float _held, float _delta)
    {
        Vector3 grip = _place.position + _place.rotation * tang;
        Pose reached = Reach(tongs, grip, tongsLength, Vector3.zero, Vector3.zero);
        if (_held < GraspShare)
        {
            Place(tongs, Blend(emptyRest, reached, Ease(_held / GraspShare)), _delta);
            Show(_place);
            return;
        }
        float lift = Ease((_held - GraspShare) / (1f - GraspShare));
        Pose pose = Blend(reached, carryRest, lift);
        pose.position += Vector3.up * (CarryLift * Mathf.Sin(lift * Mathf.PI));
        Place(tongs, pose, _delta);
        Turn(_place.rotation, lift);
    }

    // 날의 무는 자리를 집게 끝에 두고 _held만큼 집게 방향으로 돌린다
    private void Turn(Quaternion _placed, float _held)
    {
        Quaternion turn = Quaternion.Slerp(_placed, tongs.rotation * Quaternion.Euler(pinchAngles), _held);
        Vector3 tip = tongs.position + tongs.forward * tongsLength;
        Show(new Pose(tip - turn * tang, turn));
    }

    private void Show(Pose _pose)
    {
        acting = true;
        station.Moving.transform.SetPositionAndRotation(_pose.position, _pose.rotation);
        station.Moving.gameObject.SetActive(true);
    }

    internal override bool Reaches(PracticeTarget _target)
    {
        return Vector3.Distance(hands.transform.position, station.DipFor(_target).pose.position) <= DipDistance;
    }

    // 날을 통 위로 옮긴 뒤 _depth만큼 담근다. 잠겨 있는 동안 식으며 김이 오른다
    internal override void Dip(EPracticeWork _work, PracticeTarget _target, float _depth, float _delta)
    {
        Join(_work, _target);
        ForgeStation.Dip dip = station.DipFor(_target);
        over = Mathf.MoveTowards(over, 1f, _delta / OverSeconds);
        Pose bath = new Pose(dip.pose.position, dip.pose.rotation);
        Vector3 grip = bath.position + bath.rotation * tang + Vector3.up * (DipHeight * (1f - _depth));
        Pose reached = Reach(tongs, grip, tongsLength, Vector3.zero, new Vector3(0f, 0.12f, 0f), DipReach);
        Place(tongs, Blend(carryRest, reached, Ease(over)), _delta);
        // 통 위에서는 집게에 물린 방향이고, 내려가면서 통에 맞게 눕는다
        Turn(bath.rotation, 1f - Ease(over) * Ease(_depth / LevelShare));
        if (_depth > UnderShare)
        {
            float cooled = _target.Progress;
            station.Piece.CoolTo(Mathf.Lerp(startHeat, _target.CoolTo, cooled));
            Stream(dip.vapor, dip.target.transform.position, dip.perSecond * (1.2f - cooled) * _delta);
        }
    }

    private void Pump(float _delta)
    {
        float last = pump;
        pump += _delta / PumpSeconds;
        station.Blow(0.5f - 0.5f * Mathf.Cos(pump * 2f * Mathf.PI));
        if (Mathf.FloorToInt(pump + 0.5f) > Mathf.FloorToInt(last + 0.5f))
        {
            station.Puff();
        }
        Grab(Clip(hands.transform.InverseTransformPoint(station.LeverGrip.position), HandReach), _delta, 0.07f);
        // 막대를 누르는 손이 보이도록 시점을 돌린다. 막대를 따라 흔들리지 않게 중심을 본다
        hands.Glance = station.LeverView;
    }

    // 왼손으로 날을 숫돌에 눕혀 대고 앞뒤로 민다. 중간에 뒤집어 반대쪽도 간다
    private void Grind(float _progress, float _delta)
    {
        station.Spin();
        float flip = Mathf.Clamp01((_progress - FlipAt) / FlipShare);
        float away = 0.12f * Mathf.Sin(flip * Mathf.PI);
        Transform view = hands.transform;
        Transform stone = station.GrindPoint;
        Vector3 along = view.InverseTransformDirection(stone.forward);
        Vector3 outward = view.InverseTransformDirection(stone.up);
        float slide = GrindSlide * Mathf.Sin(_progress * 6f * 2f * Mathf.PI);
        Vector3 center = view.InverseTransformPoint(stone.position) + outward * (BladeGap + away) - along * (GrindOffset + slide);
        Quaternion turn = Quaternion.LookRotation(Vector3.Cross(along, outward), outward) * Quaternion.Euler(180f * Ease(flip), 0f, 0f);
        Place(blade, new Pose(center, turn), _delta);
        if (away < 0.02f)
        {
            Stream(station.Sparks, stone.position, SparksPerSecond * _delta);
        }
    }

    // 오른손을 날에서 떼어 숫돌 손잡이를 따라 돌리고, 왼손은 슴베 끝을 쥔다
    private void Reach(float _amount)
    {
        Pose held = new Pose(bladeRightGrip.position, bladeRightGrip.rotation);
        Transform view = hands.transform;
        Vector3 arm = view.InverseTransformPoint(station.Crank.position) - crankShoulder;
        Pose turned = new Pose(station.Crank.position, view.rotation * Quaternion.LookRotation(arm) * Quaternion.Euler(0f, 0f, crankRoll));
        Pose shown = Blend(held, turned, _amount);
        crankHand.SetPositionAndRotation(shown.position, shown.rotation);
        Pose guide = Blend(new Pose(bladeLeftGrip.position, bladeLeftGrip.rotation), new Pose(bladeEndGrip.position, bladeEndGrip.rotation), _amount);
        guideHand.SetPositionAndRotation(guide.position, guide.rotation);
    }

    private void Stream(ParticleSystem _particles, Vector3 _position, float _amount)
    {
        emission += _amount;
        int count = (int)emission;
        emission -= count;
        if (count > 0)
        {
            Burst(_particles, _position, count);
        }
    }
}

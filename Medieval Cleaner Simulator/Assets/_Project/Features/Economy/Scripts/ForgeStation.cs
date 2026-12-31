using System;
using System.Linq;
using UnityEngine;

// 대장간 실습장의 상태를 보여 준다. 화로의 불, 풀무, 숫돌과 쟁기 날의 휜 정도를 실습 진행에 맞춘다.
// 손에 든 날은 ForgeMotions가 그리고, 여기서는 날이 지금 어디에 있는지만 알려 준다.
public sealed class ForgeStation : MonoBehaviour
{
    // 담갔을 때 날이 놓이는 자리와 피어오르는 것
    [Serializable]
    internal sealed class Dip
    {
        [SerializeField] internal PracticeTarget target;
        [SerializeField] internal Transform pose;
        [SerializeField] internal ParticleSystem vapor;
        [SerializeField, Min(0f)] internal float perSecond = 40f;
    }

    // 놓을 자리에 비쳐 보이는 날
    [Serializable]
    private sealed class Ghost
    {
        [SerializeField] internal PracticeTarget target;
        [SerializeField] internal GameObject look;
    }

    [SerializeField] private HeatedPiece piece;
    // 켜져 있으면 날을 집게나 손에 들고 있다
    [SerializeField] private GameObject inTongs;
    [SerializeField] private GameObject inHand;
    // 집게로 옮기는 동안 보이는 날
    [SerializeField] private SkinnedMeshRenderer moving;
    // 망치질하면 펴지는 날
    [SerializeField] private SkinnedMeshRenderer[] bent;
    [SerializeField] private Material roughLook;
    [SerializeField] private Material cleanLook;
    [SerializeField] private PracticeTarget[] strikes;
    [SerializeField] private PracticeTarget grinding;
    [SerializeField] private PracticeTarget fitting;
    [SerializeField] private GameObject fittedShare;
    [SerializeField] private Dip[] dips;
    [SerializeField] private Ghost[] ghosts;
    [SerializeField] private ParticleSystem flame;
    [SerializeField] private ParticleSystem embers;
    [SerializeField] private ParticleSystem sparks;
    [SerializeField] private Light fire;
    [SerializeField] private SkinnedMeshRenderer bellows;
    [SerializeField] private Transform lever;
    [SerializeField] private Transform leverGrip;
    [SerializeField] private float leverAngle = 24f;
    [SerializeField] private Transform wheel;
    [SerializeField, Min(0f)] private float wheelSpeed = 420f;
    // 날이 닿는 곳. 앞쪽은 날 끝이 향하는 방향, 위쪽은 숫돌 바깥이다
    [SerializeField] private Transform grindPoint;
    // 숫돌과 함께 도는 손잡이에서 손이 쥐는 곳
    [SerializeField] private Transform crank;

    private const float FullWeight = 100f;
    private const float BendSpeed = 260f;
    private const float FireFade = 0.45f;
    private const float QuietFlame = 9f;
    private const float BlownFlame = 60f;
    private const float QuietLight = 1.2f;
    private const float BlownLight = 5.5f;
    private const float WheelFade = 1.6f;
    // 식힌 직후의 어두운 날에서 갈아 낸 날까지의 밝기
    private const float DullShade = 0.5f;
    private const float BrightShade = 1.15f;

    private float weight = FullWeight;
    private float blow;
    private float press;
    private float spin;
    private ParticleSystem.EmissionModule flameRate;

    internal HeatedPiece Piece => piece;
    internal bool InTongs => inTongs.activeInHierarchy;
    // 쟁기에 끼우기 시작하면 손에서 놓는다
    internal bool InHand => inHand.activeInHierarchy && !Fitting;
    internal ParticleSystem Sparks => sparks;
    internal Transform LeverGrip => leverGrip;
    // 쥐는 곳이 오르내리는 한가운데
    internal Vector3 LeverView => lever.position + Quaternion.AngleAxis(leverAngle * (0.5f - press), lever.forward) * (leverGrip.position - lever.position);
    internal Transform GrindPoint => grindPoint;
    internal Transform Crank => crank;
    internal SkinnedMeshRenderer Moving => moving;
    private bool Fitting => fitting.IsDone || fitting.Progress > 0f;
    private float Bend => FullWeight * (1f - strikes.Count(_strike => _strike.IsDone) / (float)strikes.Length);

    private void Awake()
    {
        flameRate = flame.emission;
        weight = Bend;
        Shape();
    }

    private void Update()
    {
        weight = Mathf.MoveTowards(weight, Bend, BendSpeed * Time.deltaTime);
        Shape();
        fittedShare.SetActive(Fitting);
        foreach (Ghost ghost in ghosts)
        {
            ghost.look.SetActive(ghost.target.IsReady);
        }
        blow = Mathf.MoveTowards(blow, 0f, FireFade * Time.deltaTime);
        press = Mathf.MoveTowards(press, 0f, Time.deltaTime);
        flameRate.rateOverTime = Mathf.Lerp(QuietFlame, BlownFlame, blow);
        flame.transform.localScale = Vector3.one * Mathf.Lerp(0.6f, 1.25f, blow);
        float flicker = 0.85f + 0.3f * Mathf.PerlinNoise(Time.time * 7f, 0f);
        fire.intensity = Mathf.Lerp(QuietLight, BlownLight, blow) * flicker;
        bellows.SetBlendShapeWeight(0, FullWeight * press);
        lever.localRotation = Quaternion.Euler(0f, 0f, leverAngle * press);
        spin = Mathf.MoveTowards(spin, 0f, wheelSpeed * WheelFade * Time.deltaTime);
        wheel.Rotate(0f, 0f, spin * Time.deltaTime, Space.Self);
    }

    private void Shape()
    {
        foreach (SkinnedMeshRenderer look in bent)
        {
            look.SetBlendShapeWeight(0, weight);
        }
    }

    // 풀무를 _press만큼 누른다. 눌리는 동안 불이 커진다
    internal void Blow(float _press)
    {
        if (_press > press)
        {
            blow = Mathf.Min(1f, blow + (_press - press) * 0.8f);
        }
        press = _press;
    }

    internal void Puff()
    {
        embers.Emit(14);
    }

    internal void Spin()
    {
        spin = wheelSpeed;
    }

    internal Dip DipFor(PracticeTarget _target)
    {
        return Array.Find(dips, _dip => _dip.target == _target);
    }

    // 손에 든 날도 지금까지 고친 만큼의 모습으로 보인다
    internal void Dress(SkinnedMeshRenderer _look)
    {
        bool hammered = Bend <= 0f;
        _look.sharedMaterial = hammered ? cleanLook : roughLook;
        _look.SetBlendShapeWeight(0, weight);
        piece.Paint(_look, hammered ? Mathf.Lerp(DullShade, BrightShade, grinding.Share) : 1f);
    }
}

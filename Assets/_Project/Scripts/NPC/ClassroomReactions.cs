
using System.Collections;
using UnityEngine;
using UniVRM10;

public class ClassroomReactions : MonoBehaviour
{
    [Header("Existing Animators")]
    public Animator bully;
    public Animator victim;

    [Header("Friends")]
    public Animator laughingFriend;
    public Transform laughingFriendRoot;
    public Transform observingFriendRoot;
    public ObserverTremble observerTremble;


    [Header("Look Targets")]
    public Transform bullyRoot;
    public Transform victimRoot;

    [Header("VRM Facial Expressions")]
    public Vrm10Instance bullyVrm;
    public Vrm10Instance victimVrm;
    public Vrm10Instance laughingFriendVrm;
    public Vrm10Instance observingFriendVrm;

    private string lastBullyState = "";
    private string lastVictimState = "";

    private bool startedLaughing = false;
    private bool bullyArrived = false;

    private Coroutine laughRoutine;
    private Coroutine observerRoutine;

    enum Mood
    {
        Neutral,
        Happy,
        Angry,
        Sad,
        Surprised,
        Relaxed
    }

    void Start()
    {
        SetFace(bullyVrm, Mood.Neutral);
        SetFace(victimVrm, Mood.Neutral);
        SetFace(laughingFriendVrm, Mood.Neutral);
        SetFace(observingFriendVrm, Mood.Neutral);

        // 두 친구는 처음에 피해 학생 쪽을 바라봄
        LookAtTarget(laughingFriendRoot, victimRoot);
        LookAtTarget(observingFriendRoot, victimRoot);
    }

    void Update()
    {
        // 기존 가해 학생 Animator 상태 확인
        string bullyState = ReadState(bully);

        if (bullyState != "" &&
            bullyState != lastBullyState)
        {
            lastBullyState = bullyState;
            OnBullyStateChanged(bullyState);
        }

        // 기존 피해 학생 Animator 상태 확인
        string victimState = ReadState(victim);

        if (victimState != "" &&
            victimState != lastVictimState)
        {
            lastVictimState = victimState;
            OnVictimStateChanged(victimState);
        }
    }

    string ReadState(Animator animator)
    {
        if (animator == null || !animator.isInitialized)
            return "";

        AnimatorStateInfo state =
            animator.GetCurrentAnimatorStateInfo(0);

        if (animator.IsInTransition(0))
        {
            AnimatorStateInfo next =
                animator.GetNextAnimatorStateInfo(0);

            if (next.fullPathHash != 0)
                state = next;
        }

        string[] names =
        {
            "Idle", "Point", "Laugh", "Taunt",
            "Kick", "Walking", "Talking",
            "SitIdle", "SitScared", "SitSad"
        };

        foreach (string name in names)
        {
            if (state.IsName("Base Layer." + name))
                return name;
        }

        return "";
    }

    void OnBullyStateChanged(string state)
    {
        switch (state)
        {
            case "Point":
                SetFace(bullyVrm, Mood.Angry);

                // 가해 학생 친구도 비웃기 시작
                if (!startedLaughing)
                {
                    startedLaughing = true;
                    laughRoutine = StartCoroutine(
                        LaughingFriendSequence()
                    );
                }

                SurpriseObserver(1.8f);

                if (observerTremble != null)
                    observerTremble.StartTremble(1.8f, 0.5f);

                break;

            case "Laugh":
                SetFace(bullyVrm, Mood.Happy);
                break;

            case "Taunt":
                SetFace(bullyVrm, Mood.Angry);
                break;

            case "Kick":
                SetFace(bullyVrm, Mood.Angry);

                // 책상에 발이 닿을 때쯤 놀람
                StartCoroutine(KickReaction());
                break;

            case "Talking":
                BullyArrived();
                break;
        }
    }

    void OnVictimStateChanged(string state)
    {
        switch (state)
        {
            case "SitIdle":
                SetFace(victimVrm, Mood.Neutral);
                break;

            case "SitScared":
                SetFace(victimVrm, Mood.Surprised);
                break;

            case "SitSad":
                SetFace(victimVrm, Mood.Sad);
                break;
        }
    }

    // 친구가 피해 학생을 보면서 비웃기
    IEnumerator LaughingFriendSequence()
    {
        LookAtTarget(laughingFriendRoot, victimRoot);
        SetFace(laughingFriendVrm, Mood.Happy);

        // 기존 Laughing 클립 길이 약 9.8초
        while (!bullyArrived)
        {
            if (!PlayFriendState("Laugh"))
                yield break;

            yield return new WaitForSeconds(9.8f);
        }
    }

    // 가해 학생이 친구에게 도착했을 때
    void BullyArrived()
    {
        if (bullyArrived)
            return;

        bullyArrived = true;

        if (laughRoutine != null)
            StopCoroutine(laughRoutine);

        // 친구가 가해 학생을 바라봄
        LookAtTarget(laughingFriendRoot, bullyRoot);

        // 대화 애니메이션 유지
        if (laughingFriend != null)
        {
            foreach (var parameter in laughingFriend.parameters)
            {
                if (parameter.name == "IsTalking" &&
                    parameter.type ==
                    AnimatorControllerParameterType.Bool)
                {
                    laughingFriend.SetBool("IsTalking", true);
                    break;
                }
            }
        }

        PlayFriendState("Talking");

        SetFace(laughingFriendVrm, Mood.Relaxed);
        SetFace(bullyVrm, Mood.Happy);

        Debug.Log("가해 학생 친구 대화 시작");
    }

    bool PlayFriendState(string state)
    {
        if (laughingFriend == null)
            return false;

        string fullName = "Base Layer." + state;

        if (!laughingFriend.HasState(
            0, Animator.StringToHash(fullName)))
        {
            Debug.LogWarning(
                "친구 Animator에 " + state +
                " 상태가 없습니다.");
            return false;
        }

        laughingFriend.CrossFadeInFixedTime(
            fullName, 0.15f, 0, 0f);

        return true;
    }

    // 다른 친구가 놀라는 반응
    IEnumerator KickReaction()
{
    yield return new WaitForSeconds(0.7f);
    SurpriseObserver(2.2f);

    if (observerTremble != null)
        observerTremble.StartTremble(2.2f, 1f);
}

    void SurpriseObserver(float duration)
    {
        if (observerRoutine != null)
            StopCoroutine(observerRoutine);

        observerRoutine = StartCoroutine(
            ObserverSurpriseSequence(duration)
        );
    }

    IEnumerator ObserverSurpriseSequence(float duration)
    {
        LookAtTarget(observingFriendRoot, victimRoot);
        SetFace(observingFriendVrm, Mood.Surprised);

        yield return new WaitForSeconds(duration);

        SetFace(observingFriendVrm, Mood.Neutral);
        observerRoutine = null;
    }

    // 캐릭터가 목표를 바라보도록 회전
    void LookAtTarget(Transform character, Transform target)
    {
        if (character == null || target == null)
            return;

        Vector3 direction =
            target.position - character.position;

        direction.y = 0f;

        if (direction.sqrMagnitude > 0.001f)
        {
            character.rotation =
                Quaternion.LookRotation(direction);
        }
    }

    // UniVRM 1.0 얼굴 표정
    void SetFace(Vrm10Instance vrm, Mood mood)
    {
        if (vrm == null)
            return;

        var expression = vrm.Runtime.Expression;

        expression.SetWeight(
            ExpressionKey.Happy,
            mood == Mood.Happy ? 1f : 0f);

        expression.SetWeight(
            ExpressionKey.Angry,
            mood == Mood.Angry ? 1f : 0f);

        expression.SetWeight(
            ExpressionKey.Sad,
            mood == Mood.Sad ? 1f : 0f);

        expression.SetWeight(
            ExpressionKey.Surprised,
            mood == Mood.Surprised ? 1f : 0f);

        expression.SetWeight(
            ExpressionKey.Relaxed,
            mood == Mood.Relaxed ? 1f : 0f);
    }
}

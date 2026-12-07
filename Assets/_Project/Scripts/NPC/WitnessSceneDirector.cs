
using System.Collections;
using UnityEngine;

public class WitnessSceneDirector : MonoBehaviour
{
    public Animator bully;
    public Animator victim;

    public Transform bullyTransform;
    public Transform[] bullyRoute;
    public Transform deskToShake;
    public Transform talkTarget;

    [Header("Sound Effects")]
    public AudioSource laughAudio;
    public AudioSource deskKickAudio;

    public float kickSoundDelay = 0.5f;
    public float kickSoundDuration = 0.8f;

    [Header("Victim Spot")]
    public Transform victimSpot;

    public Vector3 scaredSpotPosition =
        new Vector3(-6.137f, -3.410f, 17.785f);

    public Vector3 scaredSpotRotation =
        new Vector3(-35.179f, 180f, 0f);

    [Header("Animation Settings")]
    public float scaredSkipSeconds = 1.1f;
    public float walkSpeed = 1.2f;
    public bool playOnStart = true;

    private bool started = false;

    private Vector3 normalSpotPosition;
    private Quaternion normalSpotRotation;

    void Start()
    {
        if (playOnStart)
            PlayScene();
    }

    [ContextMenu("Play Witness Scene")]
    public void PlayScene()
    {
        if (!Application.isPlaying || started)
            return;

        if (bully == null || victim == null ||
            bullyTransform == null || victimSpot == null)
        {
            Debug.LogError("NPC 또는 Victim Spot 연결을 확인하세요!");
            return;
        }

        started = true;

        // 2번 사진의 평소 위치 저장
        normalSpotPosition = victimSpot.localPosition;
        normalSpotRotation = victimSpot.localRotation;

        bully.SetBool("IsWalking", false);
        bully.SetBool("IsTalking", false);

        PlayState(victim, "SitIdle", true);

        StartCoroutine(BullySequence());
    }

    void PlayState(
        Animator animator,
        string state,
        bool instant = false,
        float fadeTime = 0.15f,
        float startSeconds = 0f)
    {
        string fullName = "Base Layer." + state;

        if (!animator.HasState(
            0, Animator.StringToHash(fullName)))
        {
            Debug.LogError(
                animator.name + "에서 " +
                fullName + " State를 찾을 수 없습니다.");
            return;
        }

        if (instant)
        {
            animator.Play(fullName, 0, 0f);
        }
        else
        {
            animator.CrossFadeInFixedTime(
                fullName,
                fadeTime,
                0,
                startSeconds
            );
        }
    }

    IEnumerator PlayAnimation(
        Animator animator,
        string state,
        float duration)
    {
        PlayState(animator, state);
        yield return new WaitForSeconds(duration);
    }

    IEnumerator BullySequence()
    {
        // 1. 대기
        yield return PlayAnimation(
            bully, "Idle", 1f);

        // 2. 가리키기
        PlayState(bully, "Point");

        // 피해 학생이 무서워하는 자세로 변경
        StartCoroutine(
            MoveVictimSpot(
                scaredSpotPosition,
                Quaternion.Euler(scaredSpotRotation),
                0.25f
            )
        );

        // SitScared 앞부분 1.1초 건너뛰기
        PlayState(
            victim,
            "SitScared",
            false,
            0.15f,
            scaredSkipSeconds
        );

        yield return new WaitForSeconds(2.8f);

        // 3. 비웃기
        // 웃음 효과음 재생
        if (laughAudio != null)
            laughAudio.Play();

        yield return PlayAnimation(
            bully, "Laugh", 9.8f);

        // 웃음 효과음 종료
        if (laughAudio != null)
            laughAudio.Stop();

        // 4. 조롱하기
        yield return PlayAnimation(
            bully, "Taunt", 2.9f);

        // 5. 책상 차기
        PlayState(bully, "Kick");

        // 발이 책상에 닿을 때까지 대기
        yield return new WaitForSeconds(kickSoundDelay);

        // 책상 차는 효과음 재생
        StartCoroutine(PlayDeskKickSound());

        // 효과음과 동시에 책상 흔들기
        yield return StartCoroutine(ShakeDesk());

        yield return new WaitForSeconds(0.8f);

        // 6. 친구에게 이동
        bully.SetBool("IsWalking", true);
        PlayState(bully, "Walking");

        if (bullyRoute != null)
        {
            foreach (Transform spot in bullyRoute)
            {
                if (spot == null)
                    continue;

                Vector3 target = new Vector3(
                    spot.position.x,
                    bullyTransform.position.y,
                    spot.position.z
                );

                while (Vector3.Distance(
                    bullyTransform.position, target) > 0.05f)
                {
                    Vector3 direction =
                        target - bullyTransform.position;

                    if (direction.sqrMagnitude > 0.001f)
                    {
                        bullyTransform.rotation =
                            Quaternion.RotateTowards(
                                bullyTransform.rotation,
                                Quaternion.LookRotation(direction),
                                360f * Time.deltaTime
                            );
                    }

                    bullyTransform.position =
                        Vector3.MoveTowards(
                            bullyTransform.position,
                            target,
                            walkSpeed * Time.deltaTime
                        );

                    yield return null;
                }
            }
        }

        // 7. 이동 종료
        bully.SetBool("IsWalking", false);

        // 친구 바라보기
        if (talkTarget != null)
        {
            Vector3 direction =
                talkTarget.position - bullyTransform.position;

            direction.y = 0f;

            if (direction.sqrMagnitude > 0.001f)
            {
                bullyTransform.rotation =
                    Quaternion.LookRotation(direction);
            }
        }

        // 8. 친구와 대화
        bully.SetBool("IsTalking", true);
        PlayState(bully, "Talking");

        // 9. 피해 학생은 2.5초 더 겁먹은 상태 유지
        yield return new WaitForSeconds(2.5f);

        // 10. 슬픈 자세로 천천히 전환
        PlayState(victim, "SitSad", false, 1.5f);

        // 위치와 회전도 2번 사진으로 복구
        yield return StartCoroutine(
            MoveVictimSpot(
                normalSpotPosition,
                normalSpotRotation,
                1.5f
            )
        );

        Debug.Log("목격 장면 종료");
    }

    // 책상 차는 효과음 일정 시간만 재생
    IEnumerator PlayDeskKickSound()
    {
        if (deskKickAudio == null)
            yield break;

        deskKickAudio.Play();

        yield return new WaitForSeconds(kickSoundDuration);

        deskKickAudio.Stop();
    }

    // 피해 학생 위치와 회전 변경
    IEnumerator MoveVictimSpot(
        Vector3 targetPosition,
        Quaternion targetRotation,
        float duration)
    {
        Vector3 startPosition =
            victimSpot.localPosition;

        Quaternion startRotation =
            victimSpot.localRotation;

        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;

            float t = Mathf.Clamp01(
                elapsed / duration);

            t = Mathf.SmoothStep(0f, 1f, t);

            Vector3 newPosition = Vector3.Lerp(
                startPosition,
                targetPosition,
                t
            );

            Quaternion newRotation = Quaternion.Slerp(
                startRotation,
                targetRotation,
                t
            );

            ApplyVictimSpotPose(
                newPosition,
                newRotation
            );

            yield return null;
        }

        ApplyVictimSpotPose(
            targetPosition,
            targetRotation
        );
    }

    // Spot과 실제 NPC가 별개여도 같이 움직이도록 처리
    void ApplyVictimSpotPose(
        Vector3 localPosition,
        Quaternion localRotation)
    {
        Vector3 oldWorldPosition =
            victimSpot.position;

        Quaternion oldWorldRotation =
            victimSpot.rotation;

        victimSpot.localPosition = localPosition;
        victimSpot.localRotation = localRotation;

        Transform victimRoot = victim.transform;

        bool separateObjects =
            victimRoot != victimSpot &&
            !victimRoot.IsChildOf(victimSpot) &&
            !victimSpot.IsChildOf(victimRoot);

        if (separateObjects)
        {
            Quaternion deltaRotation =
                victimSpot.rotation *
                Quaternion.Inverse(oldWorldRotation);

            victimRoot.position =
                victimSpot.position +
                deltaRotation *
                (victimRoot.position - oldWorldPosition);

            victimRoot.rotation =
                deltaRotation * victimRoot.rotation;
        }
    }

    // 책상 흔들기
    IEnumerator ShakeDesk()
    {
        if (deskToShake == null)
        {
            Debug.LogWarning("책상이 연결되지 않았습니다!");
            yield break;
        }

        Debug.Log("책상 흔들기 시작: " + deskToShake.name);

        Vector3 originalPosition = deskToShake.localPosition;
        Quaternion originalRotation = deskToShake.localRotation;

        float elapsed = 0f;
        float duration = 0.9f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;

            float progress = Mathf.Clamp01(elapsed / duration);
            float strength = 1f - progress;

            float shake = Mathf.Sin(elapsed * 35f) * strength;

            // 좌우로 최대 18cm 흔들기
            deskToShake.localPosition =
                originalPosition +
                new Vector3(
                    shake * 0.18f,
                    Mathf.Abs(shake) * 0.025f,
                    0f
                );

            // 최대 6도 기울이기
            deskToShake.localRotation =
                originalRotation *
                Quaternion.Euler(0f, 0f, shake * 6f);

            yield return null;
        }

        deskToShake.localPosition = originalPosition;
        deskToShake.localRotation = originalRotation;

        Debug.Log("책상 흔들기 완료");
    }
}

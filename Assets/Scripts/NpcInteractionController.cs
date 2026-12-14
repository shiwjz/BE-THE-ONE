using UnityEngine;
public class NpcInteractionController : MonoBehaviour
{
    [Header("NPC 기본 정보")]
    [SerializeField] private NpcRole npcRole;
    [SerializeField] private DialogueLineData[] testDialogues;
    [SerializeField] private GameObject talkPromptUI; // NPC 머리 위 "A 버튼: 말 걸기" World Space UI

    [Header("Meta Quest 컨트롤러 입력")]
    [SerializeField] private OVRInput.Button interactButton = OVRInput.Button.One; // 오른손 A 버튼

    private IDialogueService _dialogueService;
    private ScenarioCompletionController _scenario;
    private bool _isPlayerInRange = false;
    private static int lastInteractionFrame = -1;

    private void Awake()
    {
        GetComponent<SphereCollider>().isTrigger = true;
        if (talkPromptUI != null) talkPromptUI.SetActive(false);
    }

    private void Start()
    {
        _scenario = FindFirstObjectByType<ScenarioCompletionController>();
        // 씬에서 IDialogueService를 구현한 매니저(팀원 B 스크립트) 탐색
        foreach (var mb in FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None))
        {
            if (mb is IDialogueService service)
            {
                _dialogueService = service;
                break;
            }
        }
    }

    private void Update()
    {
        if (!_isPlayerInRange || lastInteractionFrame == Time.frameCount
            || (_scenario != null && _scenario.IsEndConfirmationOpen))
            return;

        if (!OVRInput.GetDown(interactButton))
            return;

        if (_dialogueService == null)
        {
            lastInteractionFrame = Time.frameCount;
            Debug.Log($"[단독 테스트] {npcRole} NPC 대화 시스템 호출됨!");
            RecordActionByRole("단독 테스트 대화 완료");
        }
        else if (_dialogueService.IsDialogueActive)
        {
            lastInteractionFrame = Time.frameCount;
            _dialogueService.NextLine();
        }
        else if (IsNearestAvailableNpc())
        {
            lastInteractionFrame = Time.frameCount;
            TriggerDialogue();
        }
    }

    private bool IsNearestAvailableNpc()
    {
        var playerCamera = Camera.main;
        if (playerCamera == null)
            return true;

        Vector3 playerPosition = playerCamera.transform.position;
        NpcInteractionController nearest = this;
        float nearestDistance = (transform.position - playerPosition).sqrMagnitude;

        foreach (var npc in FindObjectsByType<NpcInteractionController>(FindObjectsSortMode.None))
        {
            if (!npc.isActiveAndEnabled || !npc._isPlayerInRange)
                continue;

            float distance = (npc.transform.position - playerPosition).sqrMagnitude;
            if (distance < nearestDistance ||
                (distance == nearestDistance && npc.GetInstanceID() < nearest.GetInstanceID()))
            {
                nearest = npc;
                nearestDistance = distance;
            }
        }

        return nearest == this;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player")) return;
        _isPlayerInRange = true;
        if (talkPromptUI != null) talkPromptUI.SetActive(true);
    }

    private void OnTriggerExit(Collider other)
    {
        if (!other.CompareTag("Player")) return;
        _isPlayerInRange = false;
        if (talkPromptUI != null) talkPromptUI.SetActive(false);
    }

    private void TriggerDialogue()
    {
        if (talkPromptUI != null) talkPromptUI.SetActive(false);

        if (npcRole == NpcRole.Teacher)
        {
            string context = ActionRecordManager.Instance != null
                ? ActionRecordManager.Instance.BuildContextForTeacherAI()
                : "";

            _dialogueService.StartTeacherAIDialogue(context, () =>
            {
                RecordActionByRole("선생님께 상황 전달 완료");
                if (_isPlayerInRange && talkPromptUI != null) talkPromptUI.SetActive(true);
            });
        }
        else
        {
            _dialogueService.StartNpcDialogue(
                npcRole,
                testDialogues,
                onDialogueFinished: () =>
                {
                    if (_isPlayerInRange && talkPromptUI != null) talkPromptUI.SetActive(true);
                }
            );
        }
    }

    private void RecordActionByRole(string detail)
    {
        if (ActionRecordManager.Instance == null) return;

        switch (npcRole)
        {
            case NpcRole.Victim:
                ActionRecordManager.Instance.RecordAction(PlayerActionType.TalkedToVictim, detail);
                break;
            case NpcRole.Bully:
                ActionRecordManager.Instance.RecordAction(PlayerActionType.IntervenedBully, detail);
                break;
            case NpcRole.Friend:
                ActionRecordManager.Instance.RecordAction(PlayerActionType.AskedFriend, detail);
                break;
            case NpcRole.Teacher:
                ActionRecordManager.Instance.RecordAction(PlayerActionType.ReportedToTeacher, detail);
                break;
        }
    }
}

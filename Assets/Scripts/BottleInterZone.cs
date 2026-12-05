using UnityEngine;

[RequireComponent(typeof(Collider))]
public class BottleInterZone : MonoBehaviour
{
    [SerializeField] private string bottleTag = "Bottle";
    private bool _isBottleGiven = false;

    private void OnTriggerEnter(Collider other)
    {
        if (_isBottleGiven) return;

        // Grab Interaction 블록은 콜라이더가 자식 오브젝트에 있는 경우가 많으므로 루트/부모까지 확인
        if (other.CompareTag(bottleTag) || (other.transform.root != null && other.transform.root.CompareTag(bottleTag)))
        {
            _isBottleGiven = true;
            ActionRecordManager.Instance?.RecordAction(PlayerActionType.BottleGiven, "피해 학생에게 물병 전달");
            Debug.Log("[행동 기록] BottleGiven 완료");
        }
    }
}
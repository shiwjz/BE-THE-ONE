using Oculus.Interaction;
using UnityEngine;

[RequireComponent(typeof(Collider))]
public class BottleInterZone : MonoBehaviour
{
    [SerializeField] private string bottleTag = "Bottle";
    [SerializeField] private DialogueManager dialogueManager;
    [SerializeField] private Transform bottlePlacementPoint;

    private bool isBottleGiven;

    private void OnTriggerStay(Collider other)
    {
        var actions = ActionRecordManager.Instance;
        if (isBottleGiven || actions == null || (dialogueManager != null && dialogueManager.ScenarioEnded))
            return;

        Rigidbody body = other.attachedRigidbody;
        Transform bottle = body != null ? body.transform : other.transform;
        if (!bottle.CompareTag(bottleTag))
            return;

        var grabPoints = bottle.GetComponentsInChildren<PointableElement>();
        foreach (var point in grabPoints)
        {
            if (point.SelectingPointsCount > 0)
                return;
        }

        isBottleGiven = true;
        if (bottlePlacementPoint != null)
        {
            if (body != null && !body.isKinematic)
            {
                body.linearVelocity = Vector3.zero;
                body.angularVelocity = Vector3.zero;
                body.isKinematic = true;
            }

            foreach (var point in grabPoints)
                point.enabled = false;

            bottle.SetParent(bottlePlacementPoint, worldPositionStays: true);
            bottle.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
        }

        actions.RecordAction(PlayerActionType.BottleGiven, "김민서 책상에 물병 놓기");
        dialogueManager?.ShowBottleThanks();
    }
}

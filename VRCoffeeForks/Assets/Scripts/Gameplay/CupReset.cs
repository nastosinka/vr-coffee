using System.Collections;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

[RequireComponent(typeof(Cup))]
[RequireComponent(typeof(Rigidbody))]
[RequireComponent(typeof(XRGrabInteractable))]
public class CupReset : MonoBehaviour
{
    private Vector3 startPosition;
    private Quaternion startRotation;
    private Transform startParent;

    private Rigidbody rb;
    private Cup cup;
    private XRGrabInteractable grab;

    private bool isReturning;

    private void Awake()
    {
        startPosition = transform.position;
        startRotation = transform.rotation;
        startParent = transform.parent;

        rb = GetComponent<Rigidbody>();
        cup = GetComponent<Cup>();
        grab = GetComponent<XRGrabInteractable>();
    }

    public void ReturnToStart()
    {
        if (isReturning)
            return;

        StartCoroutine(ReturnRoutine());
    }

    private IEnumerator ReturnRoutine()
    {
        isReturning = true;

        yield return null;

        grab.enabled = false;

        yield return null;

        cup.Clear();

        transform.SetParent(startParent, true);

        rb.isKinematic = false;
        rb.linearVelocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;

        rb.position = startPosition;
        rb.rotation = startRotation;

        transform.SetPositionAndRotation(
            startPosition,
            startRotation
        );

        Physics.SyncTransforms();

        yield return new WaitForFixedUpdate();

        grab.enabled = true;
        isReturning = false;
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (Time.timeScale == 0f)
            return;

        if (collision.gameObject.CompareTag("Floor"))
        {
            ReturnToStart();
        }
    }
}
using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class FirstPersonController : MonoBehaviour
{
    [SerializeField] private PlayerInputReader input;
    [SerializeField] private PlayerModeController mode;
    [SerializeField] private Transform cameraTransform;
    [SerializeField] private float moveSpeed = 5f;
    [SerializeField] private float jumpForce = 5f;
    [SerializeField] private float lookSensitivity = 0.1f;   // delta в пикселях, без deltaTime
    [Header("Звуки шагов")]
    [SerializeField] private AudioClip[] footstepClips;
    [SerializeField] private float stepDistance = 1.9f;
    [SerializeField] private float footstepVolume = 0.55f;
    [SerializeField] private float minFootstepSpeed = 1.0f;

    private Rigidbody _rb;
    private float _pitch;
    private bool _isGrounded;

    private Vector3 _startPos;
    private Quaternion _startRot;
    private AudioSource _footstepSource;
    private float _stepAccum;
    private Vector3 _lastStepPos;

    void Awake()
    {
        _rb = GetComponent<Rigidbody>();
        _startPos = transform.position;
        _startRot = transform.rotation;
        _lastStepPos = transform.position;

        _footstepSource = GetComponent<AudioSource>();
        if (_footstepSource == null) _footstepSource = gameObject.AddComponent<AudioSource>();
        _footstepSource.playOnAwake = false;
        _footstepSource.loop = false;
        _footstepSource.spatialBlend = 0f;

        if (footstepClips == null || footstepClips.Length == 0)
            footstepClips = Resources.LoadAll<AudioClip>("Footsteps");
    }

    void Update()
    {
        if (mode.Mode != PlayerMode.Exploring)
        {
            ResetFootsteps();
            return;
        }

        Vector2 look = input.Look * lookSensitivity;
        transform.Rotate(Vector3.up * look.x);
        _pitch = Mathf.Clamp(_pitch - look.y, -90f, 90f);
        cameraTransform.localRotation = Quaternion.Euler(_pitch, 0f, 0f);

        if (input.JumpPressed && _isGrounded)
        {
            _rb.AddForce(Vector3.up * jumpForce, ForceMode.Impulse);
            _isGrounded = false;
        }

        UpdateFootsteps();
    }

    private void UpdateFootsteps()
    {
        Vector3 pos = transform.position;
        Vector3 delta = pos - _lastStepPos;
        delta.y = 0f;
        _lastStepPos = pos;

        if (!_isGrounded)
        {
            _stepAccum = 0f;
            return;
        }

        float moved = delta.magnitude;
        if (moved <= 0.0001f) return;

        Vector3 vel = _rb.linearVelocity;
        float speed = new Vector2(vel.x, vel.z).magnitude;
        if (speed < minFootstepSpeed)
        {
            _stepAccum = 0f;
            return;
        }

        _stepAccum += moved;
        if (_stepAccum >= stepDistance)
        {
            _stepAccum -= stepDistance;
            PlayFootstep();
        }
    }

    private void PlayFootstep()
    {
        if (footstepClips == null || footstepClips.Length == 0) return;
        AudioClip clip = footstepClips[Random.Range(0, footstepClips.Length)];
        if (clip == null) return;

        _footstepSource.pitch = Random.Range(0.94f, 1.06f);
        _footstepSource.PlayOneShot(clip, footstepVolume);
    }

    private void ResetFootsteps()
    {
        _stepAccum = 0f;
        _lastStepPos = transform.position;
    }

    void FixedUpdate()
    {
        Vector3 vel = _rb.linearVelocity;

        if (mode.Mode == PlayerMode.Exploring)
        {
            Vector2 m = input.Move;
            Vector3 dir = transform.forward * m.y + transform.right * m.x;
            if (dir.sqrMagnitude > 1f) dir.Normalize();
            vel.x = dir.x * moveSpeed;
            vel.z = dir.z * moveSpeed;
        }
        else
        {
            vel.x = 0f; vel.z = 0f;   // стоим на месте, пока открыт допрос
        }

        _rb.linearVelocity = vel;
        _isGrounded = false;          // OnCollisionStay вернёт true, если опора есть
    }
    public void ResetToStart()
    {
        _rb.linearVelocity = Vector3.zero;
        _rb.angularVelocity = Vector3.zero;
        _rb.position = _startPos;
        _rb.rotation = _startRot;
        transform.SetPositionAndRotation(_startPos, _startRot);

        _pitch = 0f;
        cameraTransform.localRotation = Quaternion.identity;
        _isGrounded = false;
        _stepAccum = 0f;
        _lastStepPos = _startPos;
        if (_footstepSource != null) _footstepSource.Stop();
    }
    void OnCollisionStay(Collision collision)
    {
        foreach (var contact in collision.contacts)
            if (contact.normal.y > 0.5f) { _isGrounded = true; return; }
    }
}
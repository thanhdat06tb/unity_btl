using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public class CinematicTrailerCamera : MonoBehaviour
{
    public Vector3[] shotPositions;
    public Vector3[] shotLookTargets;
    public float totalDuration = 24f;
    public bool loopTrailer = true;

    private float _timer = 0f;
    private bool _paused = false;
    private Vector3 _smoothVel;

    private void Update()
    {
        if (shotPositions == null || shotLookTargets == null || shotPositions.Length < 2)
            return;

#if ENABLE_INPUT_SYSTEM
        if (Keyboard.current != null)
        {
            if (Keyboard.current.spaceKey.wasPressedThisFrame) _paused = !_paused;
            if (Keyboard.current.digit1Key.wasPressedThisFrame) _timer = 0f;
            if (Keyboard.current.digit2Key.wasPressedThisFrame) _timer = totalDuration * 0.35f;
            if (Keyboard.current.digit3Key.wasPressedThisFrame) _timer = totalDuration * 0.70f;
        }
#endif

        if (!_paused)
        {
            _timer += Time.deltaTime;
            if (_timer > totalDuration)
            {
                if (loopTrailer) _timer %= totalDuration;
                else _timer = totalDuration;
            }
        }

        float normalized = Mathf.Clamp01(_timer / Mathf.Max(0.1f, totalDuration));
        // Đường cong mượt hai đầu (Smoothstep kép) giúp máy quay khởi hành và dừng êm như dolly thật
        float eased = Mathf.SmoothStep(0f, 1f, Mathf.SmoothStep(0f, 1f, normalized));

        int segmentCount = shotPositions.Length - 1;
        float scaled = eased * segmentCount;
        int idx = Mathf.Min(Mathf.FloorToInt(scaled), segmentCount - 1);
        float localT = Mathf.SmoothStep(0f, 1f, scaled - idx);

        Vector3 targetPos = Vector3.Lerp(shotPositions[idx], shotPositions[idx + 1], localT);
        Vector3 lookAt = Vector3.Lerp(shotLookTargets[idx], shotLookTargets[idx + 1], localT);

        // Rung cầm tay điện ảnh rất nhẹ (Handheld Micro-sway)
        float swayX = (Mathf.PerlinNoise(Time.time * 0.35f, 1.2f) - 0.5f) * 0.22f;
        float swayY = (Mathf.PerlinNoise(2.4f, Time.time * 0.30f) - 0.5f) * 0.14f;
        Vector3 desiredPos = targetPos + new Vector3(swayX, swayY, 0f);

        transform.position = Vector3.SmoothDamp(transform.position, desiredPos, ref _smoothVel, 0.35f);

        Vector3 dir = lookAt - transform.position;
        if (dir.sqrMagnitude > 0.001f)
        {
            Quaternion targetRot = Quaternion.LookRotation(dir.normalized);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, Time.deltaTime * 4.5f);
        }
    }
}

public class CamperIdleAnimation : MonoBehaviour
{
    public Transform spineLowerTransform;
    public Transform chestTransform;
    public Transform neckTransform;
    public Transform headTransform;
    public Transform leftShoulderTransform;
    public Transform rightShoulderTransform;
    public Transform leftElbowTransform;
    public Transform rightElbowTransform;
    public int camperRole = 0; // 0: Sưởi ấm tay, 1: Vung tay trò chuyện, 2: Nướng kẹo trên lửa
    public float phaseOffset = 0f;

    [System.NonSerialized] private bool _initialized = false;
    [System.NonSerialized] private Vector3 _baseSpineEuler;
    [System.NonSerialized] private Vector3 _baseChestEuler;
    [System.NonSerialized] private Vector3 _baseNeckEuler;
    [System.NonSerialized] private Vector3 _baseHeadEuler;
    [System.NonSerialized] private Vector3 _baseLShoulderEuler;
    [System.NonSerialized] private Vector3 _baseRShoulderEuler;
    [System.NonSerialized] private Vector3 _baseLElbowEuler;
    [System.NonSerialized] private Vector3 _baseRElbowEuler;

    private void CacheBasePose()
    {
        if (_initialized) return;
        if (spineLowerTransform != null) _baseSpineEuler = spineLowerTransform.localEulerAngles;
        if (chestTransform != null) _baseChestEuler = chestTransform.localEulerAngles;
        if (neckTransform != null) _baseNeckEuler = neckTransform.localEulerAngles;
        if (headTransform != null) _baseHeadEuler = headTransform.localEulerAngles;
        if (leftShoulderTransform != null) _baseLShoulderEuler = leftShoulderTransform.localEulerAngles;
        if (rightShoulderTransform != null) _baseRShoulderEuler = rightShoulderTransform.localEulerAngles;
        if (leftElbowTransform != null) _baseLElbowEuler = leftElbowTransform.localEulerAngles;
        if (rightElbowTransform != null) _baseRElbowEuler = rightElbowTransform.localEulerAngles;
        _initialized = true;
    }

    private void Awake()
    {
        CacheBasePose();
    }

    private void LateUpdate()
    {
        CacheBasePose();
        float t = Time.time + phaseOffset;

        // Nhịp thở tự nhiên của lồng ngực cho tất cả nhân vật
        float breath = Mathf.Sin(t * 2.1f);

        if (camperRole == 0)
        {
            // Người 1: Nghiêng người sưởi ấm hai tay bên lửa trại, xoa tay và quay sang lắng nghe bạn
            if (spineLowerTransform != null)
            {
                float lean = Mathf.Sin(t * 1.15f) * 4.0f;
                float twist = Mathf.Cos(t * 0.85f) * 3.5f;
                spineLowerTransform.localRotation = Quaternion.Euler(_baseSpineEuler + new Vector3(lean, twist, 0f));
            }
            if (chestTransform != null)
            {
                chestTransform.localRotation = Quaternion.Euler(_baseChestEuler + new Vector3(breath * 2.2f, Mathf.Sin(t * 0.9f) * 3f, 0f));
            }
            if (neckTransform != null && headTransform != null)
            {
                float lookYaw = Mathf.Sin(t * 0.72f) * 20f;
                float nod = Mathf.Sin(t * 2.4f) * 4.5f;
                neckTransform.localRotation = Quaternion.Euler(_baseNeckEuler + new Vector3(nod * 0.4f, lookYaw * 0.45f, 0f));
                headTransform.localRotation = Quaternion.Euler(_baseHeadEuler + new Vector3(nod * 0.6f, lookYaw * 0.55f, Mathf.Cos(t * 0.8f) * 3f));
            }
            if (leftShoulderTransform != null && rightShoulderTransform != null)
            {
                float warmReach = Mathf.Sin(t * 1.7f) * 7f;
                leftShoulderTransform.localRotation = Quaternion.Euler(_baseLShoulderEuler + new Vector3(warmReach, 0f, Mathf.Cos(t * 2.6f) * 3f));
                rightShoulderTransform.localRotation = Quaternion.Euler(_baseRShoulderEuler + new Vector3(warmReach * 0.9f, 0f, Mathf.Sin(t * 2.6f) * 3f));
            }
            if (leftElbowTransform != null && rightElbowTransform != null)
            {
                float rub = Mathf.Sin(t * 3.8f) * 9f;
                leftElbowTransform.localRotation = Quaternion.Euler(_baseLElbowEuler + new Vector3(rub, 0f, 0f));
                rightElbowTransform.localRotation = Quaternion.Euler(_baseRElbowEuler + new Vector3(-rub, 0f, 0f));
            }
        }
        else if (camperRole == 1)
        {
            // Người 2: Kể chuyện hào hứng, xoay vai, gật đầu và vung tay diễn tả
            if (spineLowerTransform != null)
            {
                float twist = Mathf.Sin(t * 1.05f) * 6.5f;
                float lean = Mathf.Cos(t * 1.4f) * 3.5f;
                spineLowerTransform.localRotation = Quaternion.Euler(_baseSpineEuler + new Vector3(lean, twist, 0f));
            }
            if (chestTransform != null)
            {
                chestTransform.localRotation = Quaternion.Euler(_baseChestEuler + new Vector3(breath * 2.5f, Mathf.Sin(t * 1.2f) * 5f, 0f));
            }
            if (neckTransform != null && headTransform != null)
            {
                float yaw = -8f + Mathf.Sin(t * 0.95f) * 22f;
                float nod = Mathf.Sin(t * 2.9f) * 6.5f;
                neckTransform.localRotation = Quaternion.Euler(_baseNeckEuler + new Vector3(nod * 0.4f, yaw * 0.45f, 0f));
                headTransform.localRotation = Quaternion.Euler(_baseHeadEuler + new Vector3(nod * 0.6f, yaw * 0.55f, Mathf.Sin(t * 1.5f) * 4f));
            }
            if (rightShoulderTransform != null)
            {
                float pitch = -12f + Mathf.Sin(t * 2.1f) * 15f;
                float spread = 6f + Mathf.Cos(t * 1.8f) * 9f;
                rightShoulderTransform.localRotation = Quaternion.Euler(_baseRShoulderEuler + new Vector3(pitch, 0f, spread));
            }
            if (rightElbowTransform != null)
            {
                float wave = -10f + Mathf.Sin(t * 3.1f) * 18f;
                rightElbowTransform.localRotation = Quaternion.Euler(_baseRElbowEuler + new Vector3(wave, 0f, 0f));
            }
            if (leftShoulderTransform != null)
            {
                leftShoulderTransform.localRotation = Quaternion.Euler(_baseLShoulderEuler + new Vector3(Mathf.Sin(t * 1.3f) * 4f, 0f, 0f));
            }
        }
        else
        {
            // Người 3: Cầm que nướng kẹo dẻo trên lửa, xoay nhẹ cổ tay và quay sang cười nói
            if (spineLowerTransform != null)
            {
                float sway = Mathf.Sin(t * 0.95f) * 3.5f;
                spineLowerTransform.localRotation = Quaternion.Euler(_baseSpineEuler + new Vector3(Mathf.Cos(t * 1.3f) * 2.5f, sway, 0f));
            }
            if (chestTransform != null)
            {
                chestTransform.localRotation = Quaternion.Euler(_baseChestEuler + new Vector3(breath * 2.0f, 0f, 0f));
            }
            if (neckTransform != null && headTransform != null)
            {
                float yaw = Mathf.Sin(t * 0.78f) * 24f;
                float pitch = 4f + Mathf.Cos(t * 1.25f) * 4.5f;
                neckTransform.localRotation = Quaternion.Euler(_baseNeckEuler + new Vector3(pitch * 0.4f, yaw * 0.45f, 0f));
                headTransform.localRotation = Quaternion.Euler(_baseHeadEuler + new Vector3(pitch * 0.6f, yaw * 0.55f, 0f));
            }
            if (rightShoulderTransform != null)
            {
                float bob = Mathf.Sin(t * 1.6f) * 5.5f;
                rightShoulderTransform.localRotation = Quaternion.Euler(_baseRShoulderEuler + new Vector3(bob, 0f, 0f));
            }
            if (rightElbowTransform != null)
            {
                float rollStick = Mathf.Sin(t * 2.2f) * 14f;
                rightElbowTransform.localRotation = Quaternion.Euler(_baseRElbowEuler + new Vector3(Mathf.Cos(t * 1.6f) * 5f, 0f, rollStick));
            }
            if (leftShoulderTransform != null)
            {
                leftShoulderTransform.localRotation = Quaternion.Euler(_baseLShoulderEuler + new Vector3(Mathf.Cos(t * 1.3f) * 5f, 0f, 0f));
            }
        }
    }
}

public class LakeWaveMotion : MonoBehaviour
{
    public float amplitude = 0.022f;
    public float frequency = 0.35f;
    public float speed = 1.25f;

    private Mesh _mesh;
    private Vector3[] _baseVerts;
    private Color[] _baseColors;

    private void Awake()
    {
        MeshFilter mf = GetComponent<MeshFilter>();
        if (mf != null && mf.sharedMesh != null)
        {
            _mesh = Instantiate(mf.sharedMesh);
            mf.sharedMesh = _mesh;
            _baseVerts = _mesh.vertices;
            _baseColors = _mesh.colors;
        }
    }

    private void Update()
    {
        if (_mesh == null || _baseVerts == null) return;
        float t = Time.time * speed;
        Vector3[] working = new Vector3[_baseVerts.Length];

        for (int i = 0; i < _baseVerts.Length; i++)
        {
            Vector3 v = _baseVerts[i];
            // Giữ biên ngoài (alpha = 0) đứng yên tuyệt đối để không bị hở mép bờ hồ
            float edgeMask = (_baseColors != null && i < _baseColors.Length) ? _baseColors[i].a : 1f;
            float w1 = Mathf.Sin((v.x * 0.75f + v.z * 0.45f) * frequency + t) * 0.55f;
            float w2 = Mathf.Cos((v.x * 0.50f - v.z * 0.85f) * frequency * 1.3f - t * 0.85f) * 0.45f;
            v.y = (w1 + w2) * amplitude * edgeMask;
            working[i] = v;
        }

        _mesh.vertices = working;
        _mesh.RecalculateNormals();
    }
}

public class CampfireFlickerLight : MonoBehaviour
{
    public Light targetLight;
    public float baseIntensity = 5.4f;
    public float flickerAmount = 1.5f;
    public float speed = 7.0f;

    private void Awake()
    {
        if (targetLight == null) targetLight = GetComponent<Light>();
    }

    private void Update()
    {
        if (targetLight == null) return;
        float n = Mathf.PerlinNoise(Time.time * speed, 0.41f);
        targetLight.intensity = Mathf.Max(1.0f, baseIntensity + (n - 0.5f) * 2f * flickerAmount);
    }
}

public class WindSwayObject : MonoBehaviour
{
    public float swayAngle = 1.1f;
    public float swaySpeed = 1.05f;
    private Quaternion _baseRot;
    private float _phase;

    private void Start()
    {
        _baseRot = transform.localRotation;
        _phase = (transform.position.x + transform.position.z) * 0.14f;
    }

    private void Update()
    {
        float rx = Mathf.Sin(Time.time * swaySpeed + _phase) * swayAngle;
        float rz = Mathf.Cos(Time.time * swaySpeed * 0.82f + _phase) * swayAngle * 0.75f;
        transform.localRotation = _baseRot * Quaternion.Euler(rx, 0f, rz);
    }
}
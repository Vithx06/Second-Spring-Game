using UnityEngine;

namespace SecondSpring.UnityGame
{
    public sealed class FarmSceneMotion : MonoBehaviour
    {
        public SpriteRenderer target;
        public Sprite[] frames;
        public float framesPerSecond = 6;
        public float rotationSpeed;
        public float driftSpeed;
        public float phase;

        [SerializeField] private float _horizontalBound = 10.5f;

        private SpriteRenderer _renderer;
        private Vector3 _baseScale;
        private float _baseY;
        private float _baseSpeed;
        private float _currentSpeed;
        private int _direction = 1;
        private float _waitTimer;
        private bool _isClone;
        private float _cloudAlpha;

        private bool IsDrifting => Mathf.Abs(driftSpeed) > 0.0001f;
        private bool IsBird => IsDrifting && frames != null && frames.Length > 0;

        private void Awake()
        {
            _renderer = target != null ? target : GetComponent<SpriteRenderer>();
            if (_renderer != null) _cloudAlpha = _renderer.color.a;
            _baseScale = transform.localScale;
            _baseY = transform.position.y;
            _baseSpeed = Mathf.Abs(driftSpeed);
        }

        private void Start()
        {
            if (!IsDrifting) return;

            if (!IsBird)
            {
                InitializeOnScreen();
                UpdateCloudOpacity();
                return;
            }

            if (!_isClone)
            {
                for (int i = 0; i < 2; i++)
                {
                    var clone = Instantiate(this, transform.parent);
                    clone.name = name + " (" + (i + 2) + ")";
                    clone._isClone = true;
                }
            }

            Respawn(initialStagger: true);
        }

        private void UpdateCloudOpacity()
        {
            if (_renderer == null) return;

            // Mặt trời và mặt trăng ở x = 635 px trên nền rộng 1672 px, 100 px/đơn vị.
            const float skyLightX = -2.01f;
            var bounds = _renderer.bounds;
            float gap = Mathf.Abs(bounds.center.x - skyLightX) - bounds.extents.x;
            var color = _renderer.color;
            color.a = _cloudAlpha * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.45f, 1.2f, gap));
            _renderer.color = color;
        }

        private void InitializeOnScreen()
        {
            _direction = Random.value < 0.5f ? 1 : -1;
            _currentSpeed = _baseSpeed * Random.Range(0.75f, 1.3f);
            float yOffset = Random.Range(-0.35f, 0.35f);
            float x = Random.Range(-_horizontalBound * 0.85f, _horizontalBound * 0.85f);
            transform.position = new Vector3(x, _baseY + yOffset, transform.position.z);
            ApplyVisualVariation();
        }

        private void Respawn(bool initialStagger)
        {
            _direction = Random.value < 0.5f ? 1 : -1;
            _currentSpeed = _baseSpeed * Random.Range(0.8f, 1.35f);

            float yRange = IsBird ? 0.5f : 0.35f;
            float y = _baseY + Random.Range(-yRange, yRange);
            float startX = _direction > 0 ? -_horizontalBound : _horizontalBound;
            transform.position = new Vector3(startX, y, transform.position.z);

            _waitTimer = initialStagger ? Random.Range(0.5f, 6.5f)
                : IsBird ? Random.Range(1.5f, 7.5f) : Random.Range(0.5f, 5.5f);

            phase = Random.Range(0f, 4f);
            ApplyVisualVariation();
        }

        private void ApplyVisualVariation()
        {
            float scaleFactor = IsBird ? Random.Range(0.78f, 1.08f) : Random.Range(0.82f, 1.18f);
            transform.localScale = new Vector3(_baseScale.x * scaleFactor, _baseScale.y * scaleFactor, _baseScale.z);

            if (_renderer != null)
                _renderer.flipX = IsBird ? _direction < 0 : Random.value < 0.5f;
        }

        private void Update()
        {
            if (rotationSpeed != 0)
                transform.Rotate(0, 0, rotationSpeed * Time.deltaTime);

            if (IsDrifting)
            {
                if (_waitTimer > 0f)
                {
                    _waitTimer -= Time.deltaTime;
                }
                else
                {
                    transform.position += Vector3.right * (_direction * _currentSpeed * Time.deltaTime);
                    if ((_direction > 0 && transform.position.x > _horizontalBound)
                        || (_direction < 0 && transform.position.x < -_horizontalBound))
                    {
                        Respawn(initialStagger: false);
                    }
                    if (!IsBird) UpdateCloudOpacity();
                }
            }

            if (target && frames != null && frames.Length > 0)
                target.sprite = frames[(int)((Time.time + phase) * framesPerSecond) % frames.Length];
        }
    }
}

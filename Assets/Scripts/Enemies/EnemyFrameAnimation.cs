using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(SpriteRenderer))]
[RequireComponent(typeof(EnemyHealth))]
public class EnemyFrameAnimation : MonoBehaviour
{
    private const int Columns = 3;
    private const int Rows = 2;
    private const int FrameCount = Columns * Rows;
    private static readonly Dictionary<Texture2D, Sprite[]> FrameCache = new Dictionary<Texture2D, Sprite[]>();

    [SerializeField] private Texture2D spriteSheet;
    [SerializeField, Min(1f)] private float framesPerSecond = 9f;
    [SerializeField, Min(0f)] private float turnSpeed = 540f;

    private SpriteRenderer spriteRenderer;
    private EnemyHealth health;
    private Sprite[] frames;
    private Vector3 previousPosition;
    private int frameIndex;
    private float frameTimer;
    private float hitTimer;
    private Color originalColor;

    private void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
        health = GetComponent<EnemyHealth>();
        originalColor = spriteRenderer.color;
        previousPosition = transform.position;

        if (spriteSheet == null || spriteSheet.width % Columns != 0 || spriteSheet.height % Rows != 0 ||
            spriteSheet.width / Columns != spriteSheet.height / Rows)
        {
            Debug.LogError("La hoja de animacion del enemigo necesita una cuadricula de 3 x 2 celdas cuadradas.", this);
            enabled = false;
            return;
        }

        if (!FrameCache.TryGetValue(spriteSheet, out frames))
        {
            int size = spriteSheet.width / Columns;
            frames = new Sprite[FrameCount];
            for (int index = 0; index < FrameCount; index++)
            {
                int column = index % Columns;
                int rowFromTop = index / Columns;
                Rect rect = new Rect(column * size, (Rows - 1 - rowFromTop) * size, size, size);
                frames[index] = Sprite.Create(spriteSheet, rect, new Vector2(0.5f, 0.5f), size,
                    0, SpriteMeshType.FullRect);
            }
            FrameCache.Add(spriteSheet, frames);
        }

        // Enemigos de una misma oleada no deben pulsar en perfecta sincronia.
        frameIndex = (GetInstanceID() & int.MaxValue) % FrameCount;
        spriteRenderer.sprite = frames[frameIndex];
    }

    private void OnEnable()
    {
        if (health != null)
            health.Damaged += HandleDamaged;
    }

    private void OnDisable()
    {
        if (health != null)
            health.Damaged -= HandleDamaged;
        if (spriteRenderer != null)
            spriteRenderer.color = originalColor;
    }

    private void Update()
    {
        if (frames == null || !health.IsAlive)
            return;

        frameTimer += Time.deltaTime;
        float frameDuration = 1f / framesPerSecond;
        if (frameTimer >= frameDuration)
        {
            int steps = Mathf.FloorToInt(frameTimer / frameDuration);
            frameTimer -= steps * frameDuration;
            frameIndex = (frameIndex + steps) % FrameCount;
            spriteRenderer.sprite = frames[frameIndex];
        }

        if (hitTimer > 0f)
        {
            hitTimer = Mathf.Max(0f, hitTimer - Time.deltaTime);
            spriteRenderer.color = Color.Lerp(originalColor, new Color(1f, 0.35f, 0.35f, originalColor.a),
                hitTimer / 0.12f);
        }
    }

    private void LateUpdate()
    {
        Vector3 movement = transform.position - previousPosition;
        previousPosition = transform.position;
        if (movement.sqrMagnitude <= 0.000000000001f)
            return;

        float angle = Mathf.Atan2(movement.y, movement.x) * Mathf.Rad2Deg - 90f;
        Quaternion facing = Quaternion.Euler(0f, 0f, angle);
        transform.rotation = Quaternion.RotateTowards(transform.rotation, facing, turnSpeed * Time.deltaTime);
    }

    private void HandleDamaged()
    {
        hitTimer = 0.12f;
    }
}

using UnityEngine;

/// <summary>
/// Quản lý hành vi của một ngôi sao riêng lẻ sau khi nó được StarSpawner tạo ra.
/// - Tự co dãn (nếu startScale != endScale).
/// - Tự hủy sau một khoảng thời gian (lifetime).
/// - Tính toán giá trị điểm dựa trên kích thước.
/// - Phát hiện va chạm với người chơi để cộng điểm.
/// </summary>
public class StarBehavior : MonoBehaviour
{
    [Header("Star Settings")]
    public float startScale = 0.05f; // Kích thước lúc mới spawn (được gán bởi StarSpawner)
    public float endScale = 0.05f;   // Kích thước lúc sắp biến mất
    public float lifetime = 10f;     // Thời gian tồn tại (giây) (được gán bởi StarSpawner)

    // Biến này nhận giá trị từ StarSpawner để biết khoảng kích thước (min, max) tổng thể
    public Vector2 sizeRange;

    [Header("Scoring")]
    public int maxScore = 20; // Điểm tối đa (cho sao nhỏ nhất)
    public int minScore = 5;  // Điểm tối thiểu (cho sao lớn nhất)
    private int scoreValue;   // Giá trị điểm thực tế của ngôi sao này

    // === Biến nội bộ ===
    private float spawnTime; // Mốc thời gian (Time.time) lúc sao được tạo ra
    private GameManager gm;  // Tham chiếu đến GameManager để cộng điểm

    /// <summary>
    /// Hàm Start() được gọi 1 lần khi ngôi sao được tạo ra (Instantiate).
    /// </summary>
    void Start()
    {
        // Ghi lại thời điểm được tạo ra
        spawnTime = Time.time;

        // Đặt kích thước ban đầu cho ngôi sao
        transform.localScale = Vector3.one * startScale;

        // Tìm GameManager trong Scene
        gm = FindFirstObjectByType<GameManager>();

        // --- Tính toán điểm dựa trên kích thước ---
        // Mục tiêu: Sao càng nhỏ (startScale gần sizeRange.x) -> điểm càng cao (gần maxScore)

        // 1. Chuẩn hóa kích thước (Normalize)
        // Hàm Mathf.InverseLerp(A, B, V) tính toán xem V nằm ở đâu trong khoảng [A, B] và trả về giá trị (0.0 -> 1.0)
        // Bằng cách đảo ngược (sizeRange.y, sizeRange.x), chúng ta đạt được:
        // - Nếu startScale = sizeRange.y (lớn nhất) -> normalized = 0.0
        // - Nếu startScale = sizeRange.x (nhỏ nhất) -> normalized = 1.0
        float normalized = Mathf.InverseLerp(sizeRange.y, sizeRange.x, startScale);

        // 2. Ánh xạ (Map) giá trị chuẩn hóa sang thang điểm
        // Hàm Mathf.Lerp(A, B, t) tìm giá trị giữa A và B dựa trên t (0.0 -> 1.0)
        // - Nếu normalized = 0.0 (sao lớn nhất) -> Lerp trả về minScore
        // - Nếu normalized = 1.0 (sao nhỏ nhất) -> Lerp trả về maxScore
        // Mathf.RoundToInt để làm tròn điểm thành số nguyên
        scoreValue = Mathf.RoundToInt(Mathf.Lerp(minScore, maxScore, normalized));
    }

    /// <summary>
    /// Hàm Update() được gọi mỗi frame.
    /// </summary>
    void Update()
    {
        // --- Xử lý Lifetime và Co dãn ---

        // 1. Tính toán "tuổi" của ngôi sao (từ 0.0 đến 1.0)
        // (Time.time - spawnTime) = số giây đã trôi qua kể từ lúc spawn
        // Chia cho lifetime để ra tỷ lệ % tuổi thọ đã sống
        float t = (Time.time - spawnTime) / lifetime;

        // 2. Co dãn kích thước
        // Dùng Mathf.Lerp để thay đổi kích thước từ startScale đến endScale theo thời gian 't'
        // (Trong trường hợp này, startScale và endScale bằng nhau, nên sao không đổi kích thước)
        transform.localScale = Vector3.one * Mathf.Lerp(startScale, endScale, t);

        // 3. Tự hủy khi hết 'lifetime'
        // Khi 't' >= 1, nghĩa là đã hết 100% thời gian sống
        if (t >= 1f)
        {
            Destroy(gameObject); // Tự hủy
        }
    }

    /// <summary>
    /// Hàm này được tự động gọi bởi Unity khi có một Collider2D khác đi vào trigger của sao.
    /// (Yêu cầu: Ngôi sao phải có Collider2D (đánh dấu 'Is Trigger') và Rigidbody2D)
    /// </summary>
    /// <param name="other">Collider của đối tượng đã va chạm</param>
    private void OnTriggerEnter2D(Collider2D other)
    {
        // Kiểm tra xem đối tượng va chạm có phải là "Player" không
        if (other.CompareTag("Player"))
        {
            // Nếu có GameManager và người chơi "ăn" sao
            if (gm != null)
            {
                // Cộng điểm đã được tính ở hàm Start()
                gm.AddScore(scoreValue);
            }

            // Hủy ngôi sao này (vì đã được "ăn")
            Destroy(gameObject);
        }
    }
}
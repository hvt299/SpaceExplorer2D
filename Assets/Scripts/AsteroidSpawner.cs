using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// Quản lý việc tạo ra (spawn), "tái chế" (recycle) các thiên thạch.
/// Script này cũng chịu trách nhiệm tăng độ khó của game theo thời gian
/// bằng cách tăng tốc độ và số lượng thiên thạch.
/// </summary>
public class AsteroidSpawner : MonoBehaviour
{
    [Header("Asteroid Settings")]
    public GameObject asteroidPrefab; // Prefab (mẫu) của thiên thạch
    public int maxAsteroids = 5;      // Số lượng thiên thạch tối đa cùng lúc (sẽ tăng dần)
    public float spawnInterval = 2f;  // Thời gian chờ giữa 2 lần spawn (sẽ giảm dần)
    public float spawnRadius = 10f;   // Khoảng cách (lề) bên ngoài camera để spawn
    public float asteroidMinSpeed = 1f; // Tốc độ bay tối thiểu (sẽ tăng dần)
    public float asteroidMaxSpeed = 3f; // Tốc độ bay tối đa (sẽ tăng dần)

    [Header("Randomization")]
    public Vector2 sizeRange = new Vector2(0.5f, 1.5f); // Khoảng kích thước (Min, Max)
    public Vector2 rotationSpeedRange = new Vector2(-80f, 80f); // Khoảng tốc độ xoay (âm/dương)

    [Header("Difficulty")]
    public float difficultyIncreaseTime = 15f; // Cứ mỗi 15 giây, độ khó sẽ tăng
    public float speedIncrease = 0.5f;   // Lượng tốc độ được cộng thêm
    public int maxAsteroidCap = 20;      // Giới hạn tối đa của 'maxAsteroids' (không tăng vô hạn)
    public float minSpawnInterval = 0.5f; // Giới hạn tối thiểu của 'spawnInterval' (không giảm về 0)

    [HideInInspector] // Ẩn khỏi Inspector nhưng script khác (GameManager) có thể truy cập
    public bool isGameOver = false; // Cờ (flag) để dừng mọi hoạt động khi Game Over

    // === Biến nội bộ (Private) ===
    private Camera cam; // Tham chiếu đến Camera chính
    private List<GameObject> asteroids = new List<GameObject>(); // Danh sách quản lý các thiên thạch đang hoạt động
    private float nextSpawnTime = 0f; // Mốc thời gian được phép spawn tiếp theo
    private float difficultyTimer = 0f; // Bộ đếm thời gian để tăng độ khó

    /// <summary>
    /// Hàm Start() được gọi 1 lần khi game bắt đầu.
    /// </summary>
    void Start()
    {
        cam = Camera.main; // Lấy camera chính
    }

    /// <summary>
    /// Hàm Update() được gọi mỗi frame.
    /// </summary>
    void Update()
    {
        // ✅ Nếu game đã kết thúc (GameManager báo), dừng mọi hoạt động
        if (isGameOver) return;

        // --- 1️⃣ Xử lý Spawn thiên thạch ---
        // Kiểm tra: 1. Đã đến thời điểm spawn chưa?
        //           2. Số lượng thiên thạch hiện tại có ít hơn giới hạn không?
        if (Time.time >= nextSpawnTime && asteroids.Count < maxAsteroids)
        {
            SpawnAsteroid(); // Gọi hàm tạo thiên thạch
            // Đặt lại mốc thời gian spawn tiếp theo
            nextSpawnTime = Time.time + spawnInterval;
        }

        // --- 2️⃣ Xử lý Tăng độ khó ---
        difficultyTimer += Time.deltaTime; // Tăng bộ đếm thời gian mỗi frame
        if (difficultyTimer >= difficultyIncreaseTime) // Nếu đã đủ thời gian
        {
            difficultyTimer = 0f; // Reset bộ đếm

            // Tăng tốc độ bay
            asteroidMinSpeed += speedIncrease;
            asteroidMaxSpeed += speedIncrease;

            // Tăng số lượng tối đa (nếu chưa đạt giới hạn 'Cap')
            if (maxAsteroids < maxAsteroidCap) maxAsteroids++;

            // Giảm thời gian chờ spawn (nếu chưa đạt giới hạn 'Min')
            if (spawnInterval > minSpawnInterval) spawnInterval -= 0.1f;

            // In ra Console để theo dõi (rất hữu ích khi debug)
            Debug.Log($"[AsteroidSpawner] Tăng độ khó → Speed: {asteroidMinSpeed:F1}-{asteroidMaxSpeed:F1}, Max: {maxAsteroids}");
        }

        // --- 3️⃣ Xử lý Tái chế (Recycle) ---
        // Duyệt NGƯỢC danh sách (từ cuối về đầu)
        // (Đây là cách làm chuẩn khi cần xóa phần tử khỏi List trong khi đang duyệt)
        for (int i = asteroids.Count - 1; i >= 0; i--)
        {
            GameObject asteroid = asteroids[i];

            // Nếu thiên thạch đã bị hủy (ví dụ: bị đạn bắn trúng)
            if (asteroid == null)
            {
                asteroids.RemoveAt(i); // Xóa nó khỏi danh sách quản lý
                continue; // Chuyển sang phần tử tiếp theo
            }

            // Kiểm tra xem thiên thạch có bay ra khỏi màn hình quá xa không
            if (IsOutOfBounds(asteroid.transform.position))
            {
                // Thay vì Hủy (Destroy) và Tạo mới (Instantiate) -> Tái chế (Recycle)
                // (Tiết kiệm hiệu năng hơn rất nhiều)
                RecycleAsteroid(asteroid);
            }
        }
    }

    // -------------------------------
    // 🪐 Spawn và setup thiên thạch
    // -------------------------------

    /// <summary>
    /// Tạo ra một thiên thạch mới hoàn toàn.
    /// </summary>
    void SpawnAsteroid()
    {
        // Lấy 1 vị trí ngẫu nhiên bên ngoài màn hình
        Vector2 spawnPos = GetSpawnPositionOutsideCamera();

        // Tạo (Instantiate) thiên thạch từ prefab tại vị trí đó
        GameObject asteroid = Instantiate(asteroidPrefab, spawnPos, Quaternion.identity);

        SetupAsteroid(asteroid); // Cấu hình các thuộc tính (tốc độ, hướng, ...)
        asteroids.Add(asteroid); // Thêm vào danh sách quản lý
    }

    /// <summary>
    /// Cấu hình các thuộc tính cho thiên thạch (dùng cho cả Spawn mới và Recycle).
    /// </summary>
    void SetupAsteroid(GameObject asteroid)
    {
        // Gán kích thước ngẫu nhiên
        float randomScale = Random.Range(sizeRange.x, sizeRange.y);
        asteroid.transform.localScale = new Vector3(randomScale, randomScale, 1f);

        // Lấy component Rigidbody2D
        Rigidbody2D rb = asteroid.GetComponent<Rigidbody2D>();
        rb.gravityScale = 0; // Đảm bảo thiên thạch không bị trọng lực kéo

        // Gán tốc độ xoay ngẫu nhiên
        rb.angularVelocity = Random.Range(rotationSpeedRange.x, rotationSpeedRange.y);

        // --- Tính toán hướng bay ---
        // Hướng bay = (Điểm đến) - (Điểm bắt đầu)
        // Chúng ta muốn nó bay về tâm màn hình (vị trí của camera)
        Vector2 targetDir = ((Vector2)cam.transform.position - (Vector2)asteroid.transform.position).normalized;
        // .normalized để lấy vector đơn vị (độ dài = 1), chỉ giữ lại hướng

        // Lấy tốc độ ngẫu nhiên (dựa trên độ khó hiện tại)
        float speed = Random.Range(asteroidMinSpeed, asteroidMaxSpeed);

        // Gán vận tốc = Hướng * Tốc độ
        rb.linearVelocity = targetDir * speed;

        // Gán một góc xoay ban đầu ngẫu nhiên (cho đẹp mắt, không trùng lặp)
        asteroid.transform.Rotate(0, 0, Random.Range(0f, 360f));
    }

    /// <summary>
    /// Tái sử dụng một thiên thạch đã bay ra khỏi màn hình.
    /// </summary>
    void RecycleAsteroid(GameObject asteroid)
    {
        // 1. Đưa thiên thạch về 1 vị trí spawn mới bên ngoài màn hình
        asteroid.transform.position = GetSpawnPositionOutsideCamera();

        // 2. Cấu hình lại (cho nó tốc độ, kích thước, hướng bay mới)
        SetupAsteroid(asteroid);
    }

    // -------------------------------
    // 📍 Các hàm hỗ trợ tính toán vị trí
    // -------------------------------

    /// <summary>
    /// Lấy một vị trí ngẫu nhiên bên ngoài 1 trong 4 cạnh của camera.
    /// </summary>
    Vector2 GetSpawnPositionOutsideCamera()
    {
        // Tính toán kích thước của camera
        float halfHeight = cam.orthographicSize;
        float halfWidth = halfHeight * cam.aspect;

        // Chọn ngẫu nhiên 1 trong 4 cạnh (0=Trên, 1=Dưới, 2=Trái, 3=Phải)
        int edge = Random.Range(0, 4);
        Vector2 pos = Vector2.zero;

        // 'spawnRadius' là khoảng lề bên ngoài
        switch (edge)
        {
            case 0: // Top (Trên)
                pos = new Vector2(Random.Range(-halfWidth, halfWidth), halfHeight + spawnRadius);
                break;
            case 1: // Bottom (Dưới)
                pos = new Vector2(Random.Range(-halfWidth, halfWidth), -halfHeight - spawnRadius);
                break;
            case 2: // Left (Trái)
                pos = new Vector2(-halfWidth - spawnRadius, Random.Range(-halfHeight, halfHeight));
                break;
            case 3: // Right (Phải)
                pos = new Vector2(halfWidth + spawnRadius, Random.Range(-halfHeight, halfHeight));
                break;
        }

        // Trả về vị trí đã tính (cộng thêm vị trí của camera, phòng khi camera di chuyển)
        return pos + (Vector2)cam.transform.position;
    }

    /// <summary>
    /// Kiểm tra xem một vị trí có nằm "quá xa" bên ngoài camera hay không.
    /// </summary>
    bool IsOutOfBounds(Vector2 pos)
    {
        float halfHeight = cam.orthographicSize;
        float halfWidth = halfHeight * cam.aspect;

        // Kiểm tra xem có ra khỏi vùng đệm (lớn hơn 2 lần lề) không
        return pos.x < -halfWidth - spawnRadius * 2 ||
               pos.x > halfWidth + spawnRadius * 2 ||
               pos.y < -halfHeight - spawnRadius * 2 ||
               pos.y > halfHeight + spawnRadius * 2;
    }

    // -------------------------------
    // 💥 Xóa toàn bộ thiên thạch khi Game Over
    // -------------------------------

    /// <summary>
    /// Hàm công khai (public) được gọi bởi GameManager khi Game Over.
    /// </summary>
    public void DestroyAllAsteroids()
    {
        // Duyệt qua tất cả thiên thạch trong danh sách
        foreach (GameObject asteroid in asteroids)
        {
            // Nếu nó còn tồn tại (chưa bị hủy)
            if (asteroid != null)
                Destroy(asteroid); // Hủy GameObject đó
        }
        asteroids.Clear(); // Xóa sạch danh sách quản lý
    }
}
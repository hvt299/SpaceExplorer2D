using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// Quản lý việc tạo ra (spawn) các ngôi sao (Star) trên màn hình.
/// Script này sẽ tạo sao định kỳ, giới hạn số lượng sao,
/// đảm bảo chúng không spawn quá gần nhau, và gán kích thước ngẫu nhiên.
/// </summary>
public class StarSpawner : MonoBehaviour
{
    [Header("Star Settings")]
    public GameObject starPrefab; // Prefab (mẫu) của ngôi sao sẽ được tạo
    public int maxStars = 10; // Số lượng sao tối đa được phép xuất hiện cùng lúc
    public float spawnInterval = 2f; // Thời gian (giây) chờ giữa 2 lần tạo sao
    public Vector2 sizeRange = new Vector2(0.05f, 0.15f); // Khoảng kích thước (Min, Max) của sao
    public float starLifetime = 10f; // Thời gian tồn tại của 1 ngôi sao trước khi tự hủy

    [Header("Spawn Settings")]
    public float spawnMargin = 0.5f; // Khoảng đệm (lề) so với mép camera (tránh spawn ngay mép)
    public float minDistanceBetweenStars = 0.5f; // Khoảng cách tối thiểu giữa các sao khi spawn

    // Ẩn biến này khỏi Inspector nhưng vẫn cho phép script khác (như GameManager) truy cập
    [HideInInspector]
    public bool isGameOver = false; // Biến cờ (flag) để dừng việc tạo sao khi game kết thúc

    // === Biến nội bộ (Private) ===
    private Camera cam; // Tham chiếu đến Camera chính
    private List<GameObject> stars = new List<GameObject>(); // Danh sách (List) để lưu và quản lý các sao đã tạo
    private float nextSpawnTime = 0f; // Biến theo dõi thời điểm được phép tạo sao tiếp theo

    /// <summary>
    /// Hàm Start() được gọi 1 lần khi game bắt đầu.
    /// </summary>
    void Start()
    {
        // Lấy Camera chính của Scene
        cam = Camera.main;
    }

    /// <summary>
    /// Hàm Update() được gọi mỗi frame.
    /// </summary>
    void Update()
    {
        // Nếu game đã kết thúc, không làm gì cả (dừng tạo sao)
        if (isGameOver) return;

        // --- Kiểm tra điều kiện tạo sao ---
        // 1. Đã đến thời điểm tạo sao chưa (Time.time >= nextSpawnTime)
        // 2. Số lượng sao hiện tại có ít hơn mức tối đa cho phép không
        if (Time.time >= nextSpawnTime && stars.Count < maxStars)
        {
            SpawnStar(); // Gọi hàm tạo sao
            // Đặt lại thời điểm tạo sao tiếp theo
            nextSpawnTime = Time.time + spawnInterval;
        }

        // --- Dọn dẹp danh sách 'stars' ---
        // (Rất quan trọng để giữ 'stars.Count' luôn chính xác)
        // Chúng ta dùng vòng lặp NGƯỢC (từ cuối về đầu)
        // Đây là cách làm chuẩn khi cần xóa phần tử khỏi List trong khi đang duyệt nó.
        for (int i = stars.Count - 1; i >= 0; i--)
        {
            // Nếu ngôi sao tại vị trí 'i' đã bị hủy (ví dụ: hết lifetime, bị bắn trúng)
            // thì nó sẽ trở thành 'null'
            if (stars[i] == null)
            {
                // Xóa phần tử 'null' đó ra khỏi danh sách
                stars.RemoveAt(i);
            }
        }
    }

    /// <summary>
    /// Hàm thực hiện việc tạo ra một ngôi sao mới.
    /// </summary>
    void SpawnStar()
    {
        // --- Tính toán giới hạn màn hình (giống PlayerController) ---
        float halfHeight = cam.orthographicSize;
        float halfWidth = halfHeight * cam.aspect;

        Vector2 spawnPos; // Biến lưu vị trí sẽ tạo sao
        int attempts = 0; // Biến đếm số lần thử, để tránh lặp vô hạn

        // --- Vòng lặp tìm vị trí hợp lệ ---
        // Vòng lặp 'do-while' sẽ chạy ít nhất 1 lần
        do
        {
            // Lấy 1 vị trí X ngẫu nhiên trong màn hình (có trừ lề 'spawnMargin')
            float randomX = Random.Range(
                cam.transform.position.x - halfWidth + spawnMargin,
                cam.transform.position.x + halfWidth - spawnMargin
            );
            // Lấy 1 vị trí Y ngẫu nhiên
            float randomY = Random.Range(
                cam.transform.position.y - halfHeight + spawnMargin,
                cam.transform.position.y + halfHeight - spawnMargin
            );

            spawnPos = new Vector2(randomX, randomY); // Vị trí thử nghiệm

            attempts++; // Tăng số lần thử

            // Nếu thử quá 20 lần mà vẫn không tìm được chỗ trống,
            // thì chấp nhận vị trí hiện tại và thoát (break)
            // (Điều này tránh game bị treo nếu 'minDistance' quá lớn hoặc màn hình quá chật)
            if (attempts > 20)
            {
                Debug.LogWarning("Không tìm thấy vị trí hợp lệ cho sao sau 20 lần thử.");
                break;
            }

        } // Tiếp tục lặp nếu vị trí tìm được KHÔNG hợp lệ (!IsValidPosition)
        while (!IsValidPosition(spawnPos));

        // --- Tạo sao ---
        // Tạo (Instantiate) 1 bản sao của 'starPrefab' tại vị trí 'spawnPos'
        GameObject star = Instantiate(starPrefab, spawnPos, Quaternion.identity);

        // --- Cấu hình cho sao ---
        // Lấy 1 giá trị kích thước (scale) ngẫu nhiên trong khoảng (min, max)
        float scale = Random.Range(sizeRange.x, sizeRange.y);

        // Thử lấy component 'StarBehavior' từ ngôi sao vừa tạo
        StarBehavior sb = star.GetComponent<StarBehavior>();
        if (sb != null)
        {
            // Nếu sao có script StarBehavior (dùng để làm hiệu ứng, v.v.)
            // thì gán các giá trị cho nó
            sb.startScale = scale;
            sb.endScale = scale;
            sb.lifetime = starLifetime;
            sb.sizeRange = sizeRange; // (Như chú thích gốc)
        }
        else
        {
            // Nếu sao không có script StarBehavior (chỉ là 1 sprite đơn giản)
            // thì gán kích thước (scale) trực tiếp
            star.transform.localScale = Vector3.one * scale;
        }

        // Thêm ngôi sao vừa tạo vào danh sách quản lý
        stars.Add(star);
    }

    /// <summary>
    /// Hàm kiểm tra xem vị trí 'pos' có quá gần các sao khác hay không.
    /// </summary>
    /// <param name="pos">Vị trí muốn kiểm tra</param>
    /// <returns>True (hợp lệ) nếu đủ xa, False (không hợp lệ) nếu quá gần</returns>
    bool IsValidPosition(Vector2 pos)
    {
        // Duyệt qua tất cả các sao đang có trong danh sách
        foreach (GameObject s in stars)
        {
            // Bỏ qua nếu sao trong list đã bị hủy (đã là null)
            if (s == null) continue;

            // Tính khoảng cách giữa vị trí mới 'pos' và vị trí sao cũ 's'
            if (Vector2.Distance(pos, s.transform.position) < minDistanceBetweenStars)
            {
                // Nếu khoảng cách nhỏ hơn mức tối thiểu -> Vị trí KHÔNG hợp lệ
                return false;
            }
        }

        // Nếu duyệt hết danh sách mà không có sao nào quá gần -> Vị trí HỢP LỆ
        return true;
    }

    /// <summary>
    /// Hàm công khai (public) để hủy tất cả các sao đang có.
    /// (Thường được gọi bởi GameManager khi Game Over hoặc Chuyển Scene)
    /// </summary>
    public void DestroyAllStars()
    {
        // Lại dùng vòng lặp ngược để xóa
        for (int i = stars.Count - 1; i >= 0; i--)
        {
            // Nếu sao tại vị trí 'i' vẫn còn tồn tại
            if (stars[i] != null)
            {
                // Hủy GameObject đó khỏi Scene
                Destroy(stars[i]);
            }
        }
        // Xóa sạch tất cả các phần tử trong danh sách (List)
        stars.Clear();
    }
}
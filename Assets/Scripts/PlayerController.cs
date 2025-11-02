using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections;

/// <summary>
/// Quản lý tất cả các hành vi của tàu người chơi:
/// - Di chuyển
/// - Bắn đạn
/// - Nhận sát thương và xử lý máu
/// - Trạng thái bất tử tạm thời
/// - Giới hạn di chuyển trong màn hình
/// </summary>
public class PlayerController : MonoBehaviour
{
    // === CÁC BIẾN CÀI ĐẶT TRÊN EDITOR ===
    // [Header] giúp nhóm các biến lại cho dễ nhìn trên Inspector của Unity

    [Header("Movement Settings")]
    public float moveSpeed = 5f; // Tốc độ di chuyển của tàu

    [Header("Health Settings")]
    public int playerHealth = 3; // Máu (hoặc số mạng) ban đầu của người chơi
    public GameObject explosionEffect; // Prefab hiệu ứng nổ (sẽ được tạo ra khi tàu trúng đạn)
    private bool isInvincible = false; // Biến cờ (flag) để kiểm tra tàu có đang trong trạng thái bất tử hay không

    [Header("Shield Settings")]
    public GameObject shieldEffectPrefab; // Prefab của hiệu ứng khiên (thường là Particle System hoặc Sprite)
    private GameObject activeShield;     // Biến lưu trữ đối tượng khiên đang được hiển thị (để hủy sau)
    public float shieldDuration = 2f;    // Thời gian khiên tồn tại (Lưu ý: code hiện tại đang dùng 2s cố định trong Coroutine)

    [Header("Shooting Settings")]
    public GameObject bulletPrefab;      // Prefab viên đạn sẽ bắn ra
    public Transform firePoint;          // Điểm bắn (một GameObject con đặt ở mũi tàu)
    public float fireRate = 0.25f;       // Tốc độ bắn (thời gian chờ giữa 2 phát bắn, 0.25f = 4 phát/giây)
    private float nextFireTime = 0f;     // Biến theo dõi thời điểm được phép bắn phát tiếp theo

    // === CÁC BIẾN NỘI BỘ (PRIVATE) ===
    private Rigidbody2D rb; // Component vật lý 2D để di chuyển tàu
    private Vector2 moveInput; // Vector lưu trữ hướng di chuyển (từ Input)

    // Biến dùng để giới hạn di chuyển
    private Camera cam; // Tham chiếu đến Camera chính
    private float halfWidth; // Nửa chiều rộng của màn hình camera
    private float halfHeight; // Nửa chiều cao của màn hình camera
    private float shipHalfWidth; // Nửa chiều rộng của tàu
    private float shipHalfHeight; // Nửa chiều cao của tàu

    /// <summary>
    /// Hàm Start() được gọi 1 lần duy nhất khi đối tượng được tạo ra (khi bắt đầu game).
    /// Dùng để khởi tạo các giá trị ban đầu.
    /// </summary>
    void Start()
    {
        // Lấy các component cần thiết từ chính GameObject này
        rb = GetComponent<Rigidbody2D>();
        cam = Camera.main; // Lấy Camera chính của Scene

        // --- Tính toán giới hạn màn hình ---
        // (Chỉ hoạt động đúng nếu Camera là Orthographic)
        halfHeight = cam.orthographicSize; // Nửa chiều cao của camera
        halfWidth = halfHeight * cam.aspect; // Nửa chiều rộng = nửa chiều cao * tỷ lệ khung hình

        // --- Tính toán kích thước của tàu ---
        SpriteRenderer sr = GetComponent<SpriteRenderer>();
        if (sr != null) // Kiểm tra xem có SpriteRenderer không
        {
            // sr.bounds.extents là vector (x, y, z) chứa 1/2 kích thước của đối tượng
            shipHalfWidth = sr.bounds.extents.x;
            shipHalfHeight = sr.bounds.extents.y;
        }
        else
        {
            Debug.LogWarning("PlayerController không tìm thấy SpriteRenderer để tính toán kích thước.");
        }


        // --- Khởi tạo UI Máu ---
        // Tìm GameManager trong Scene
        GameManager gm = FindFirstObjectByType<GameManager>();
        if (gm != null)
        {
            // Cập nhật UI máu lúc bắt đầu game
            gm.SetPlayerHealth(playerHealth);
        }
    }

    /// <summary>
    /// Hàm Update() được gọi mỗi frame.
    /// Thường dùng để xử lý Input (như nhấn phím, chuột).
    /// </summary>
    void Update()
    {
        // --- Xử lý Input di chuyển ---
        // Input.GetAxisRaw trả về -1, 0, hoặc 1 (không có gia tốc)
        float moveX = Input.GetAxisRaw("Horizontal"); // Phím A/D hoặc Trái/Phải
        float moveY = Input.GetAxisRaw("Vertical");   // Phím W/S hoặc Lên/Xuống

        // .normalized đảm bảo tàu di chuyển với tốc độ không đổi
        // (ngăn việc đi chéo nhanh hơn đi thẳng)
        moveInput = new Vector2(moveX, moveY).normalized;

        // --- Xử lý Bắn đạn ---
        // Nếu nhấn chuột trái (GetMouseButton(0)) VÀ thời gian hiện tại (Time.time) đã lớn hơn thời điểm được phép bắn
        if (Input.GetMouseButton(0) && Time.time >= nextFireTime)
        {
            Shoot(); // Gọi hàm bắn
            // Đặt lại thời điểm được bắn tiếp theo
            nextFireTime = Time.time + fireRate;
        }

        // --- Cập nhật vị trí khiên ---
        // Nếu khiên đang được bật (activeShield không rỗng)
        if (activeShield != null)
        {
            // Đảm bảo khiên luôn di chuyển theo tàu
            // (Lưu ý: Việc này cũng có thể làm bằng cách SetParent, như trong hàm InvincibleBlink)
            activeShield.transform.position = transform.position;
        }
    }

    /// <summary>
    /// Hàm FixedUpdate() được gọi theo một tần suất cố định (mặc định là 50 lần/giây).
    /// Thường dùng để xử lý các thao tác Vật lý (Physics) như di chuyển Rigidbody.
    /// </summary>
    void FixedUpdate()
    {
        // --- Di chuyển tàu ---
        // Di chuyển bằng cách gán vận tốc (linearVelocity) cho Rigidbody
        rb.linearVelocity = moveInput * moveSpeed;

        // --- Giới hạn trong màn hình ---
        Vector3 pos = transform.position; // Lấy vị trí hiện tại

        // Hàm Mathf.Clamp(value, min, max) sẽ giữ 'value' luôn nằm trong khoảng [min, max]
        // Giới hạn trục X: từ (-nửa rộng cam + nửa rộng tàu) đến (nửa rộng cam - nửa rộng tàu)
        pos.x = Mathf.Clamp(pos.x, -halfWidth + shipHalfWidth, halfWidth - shipHalfWidth);
        // Giới hạn trục Y: tương tự
        pos.y = Mathf.Clamp(pos.y, -halfHeight + shipHalfHeight, halfHeight - shipHalfHeight);

        transform.position = pos; // Cập nhật lại vị trí đã được giới hạn
    }

    /// <summary>
    /// Hàm này được tự động gọi bởi Unity khi tàu va chạm vật lý với một đối tượng khác (Collision2D).
    /// (Yêu cầu cả 2 đối tượng phải có Collider2D, và ít nhất 1 đối tượng có Rigidbody2D).
    /// </summary>
    /// <param name="collision">Thông tin về vụ va chạm</param>
    void OnCollisionEnter2D(Collision2D collision)
    {
        // Kiểm tra xem có va chạm với đối tượng có tag "Asteroid" VÀ tàu không đang bất tử
        if (collision.gameObject.CompareTag("Asteroid") && !isInvincible)
        {
            playerHealth--; // Trừ máu
            Debug.Log("Player hit! Remaining health: " + playerHealth);

            // 🔹 Cập nhật health UI
            GameManager gm = FindFirstObjectByType<GameManager>();
            if (gm != null)
            {
                gm.SetPlayerHealth(playerHealth);
            }

            // 🔹 Spawn hiệu ứng nổ
            if (explosionEffect != null)
            {
                // Tạo một bản sao (Instantiate) của prefab nổ tại vị trí tàu, không xoay (Quaternion.identity)
                Instantiate(explosionEffect, transform.position, Quaternion.identity);
            }

            // --- Xử lý khi hết máu hoặc còn máu ---
            if (playerHealth <= 0)
            {
                // 💀 Game Over
                Debug.Log("Player destroyed — triggering Game Over");

                if (gm != null)
                {
                    gm.GameOver(); // Gọi hàm GameOver trong GameManager
                }

                Destroy(gameObject); // Hủy đối tượng tàu
            }
            else
            {
                // ✨ Nếu còn máu -> Bất tử tạm thời
                // Bắt đầu Coroutine để xử lý nhấp nháy và bất tử
                StartCoroutine(InvincibleBlink());
            }
        }
    }

    /// <summary>
    /// Coroutine (tiểu trình) để xử lý trạng thái bất tử và nhấp nháy.
    /// Coroutine cho phép hàm tạm dừng (yield) mà không chặn đứng toàn bộ game.
    /// </summary>
    private IEnumerator InvincibleBlink()
    {
        isInvincible = true; // Bật trạng thái bất tử (để không bị trừ máu liên tục)
        SpriteRenderer sr = GetComponent<SpriteRenderer>();

        // 🔹 Tạo Shield hiệu ứng nếu có Prefab
        if (shieldEffectPrefab != null)
        {
            // Tạo khiên tại vị trí tàu
            activeShield = Instantiate(shieldEffectPrefab, transform.position, Quaternion.identity);
            // Gán khiên làm con của tàu (để khiên di chuyển theo tàu)
            activeShield.transform.SetParent(transform);
        }

        // --- Vòng lặp nhấp nháy ---
        // Lặp 10 lần, mỗi lần nghỉ 0.2 giây -> Tổng cộng 2 giây bất tử
        for (int i = 0; i < 10; i++)
        {
            sr.enabled = !sr.enabled; // Đảo ngược trạng thái bật/tắt của SpriteRenderer (hiện -> ẩn -> hiện...)
            yield return new WaitForSeconds(0.2f); // Tạm dừng Coroutine 0.2 giây
        }

        // --- Kết thúc bất tử ---
        sr.enabled = true; // Đảm bảo sprite hiện lại (phòng trường hợp kết thúc lúc đang ẩn)
        isInvincible = false; // Tắt trạng thái bất tử

        // 🔹 Hủy Shield sau khi hết bất tử
        if (activeShield != null)
        {
            Destroy(activeShield);
        }
    }

    /// <summary>
    /// Hàm xử lý việc tạo ra viên đạn.
    /// </summary>
    private void Shoot()
    {
        // Kiểm tra an toàn, nếu chưa gán prefab đạn hoặc điểm bắn thì thoát
        if (bulletPrefab == null || firePoint == null)
        {
            Debug.LogWarning("Chưa thiết lập Bullet Prefab hoặc Fire Point!");
            return;
        }

        // Tạo 1 bản sao của 'bulletPrefab' tại vị trí 'firePoint.position' 
        // và góc xoay 'firePoint.rotation'
        GameObject bullet = Instantiate(bulletPrefab, firePoint.position, firePoint.rotation);

        // (Viên đạn tự nó sẽ có script (ví dụ: BulletBehavior.cs) để bay về phía trước)
    }
}
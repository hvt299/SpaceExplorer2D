using UnityEngine;

/// <summary>
/// Quản lý hành vi của một viên đạn sau khi được bắn ra từ tàu Player.
/// - Tự bay về phía trước.
/// - Tự hủy sau một khoảng thời gian nhất định (lifetime).
/// - Xử lý va chạm khi trúng mục tiêu (ví dụ: Asteroid).
/// </summary>
public class BulletBehavior : MonoBehaviour
{
    // Tốc độ di chuyển của viên đạn
    public float speed = 10f;

    // Thời gian (tính bằng giây) viên đạn tồn tại trước khi tự hủy
    // (Điều này ngăn cản việc đạn bay vô tận và gây tốn tài nguyên)
    public float lifetime = 2f;

    /// <summary>
    /// Hàm Start() được gọi 1 lần duy nhất khi viên đạn được tạo ra (Instantiate).
    /// </summary>
    void Start()
    {
        // Lên lịch để hủy GameObject (viên đạn) này sau 'lifetime' giây.
        // Ví dụ: nếu lifetime = 2, viên đạn sẽ tự động biến mất sau 2 giây.
        Destroy(gameObject, lifetime);
    }

    /// <summary>
    /// Hàm Update() được gọi mỗi frame.
    /// Dùng để xử lý logic di chuyển của viên đạn.
    /// </summary>
    void Update()
    {
        // Di chuyển viên đạn bằng hàm Translate.
        // Vector3.up (tương đương new Vector3(0, 1, 0)) đại diện cho hướng "lên" (forward)
        // trong hệ tọa độ cục bộ (Local Space) của viên đạn.
        // Vì viên đạn được tạo ra với góc xoay của FirePoint (firePoint.rotation),
        // nên "up" của nó chính là hướng "thẳng về phía trước".
        //
        // Phép toán: (Hướng) * (Tốc độ) * (Thời gian giữa các frame)
        // Time.deltaTime đảm bảo tốc độ di chuyển mượt mà, không bị ảnh hưởng
        // bởi sự thay đổi của frame rate (FPS).
        transform.Translate(Vector3.up * speed * Time.deltaTime);
    }

    /// <summary>
    /// Hàm này được tự động gọi bởi Unity khi Collider2D của đạn
    /// (được đánh dấu 'Is Trigger' = true) va chạm với một Collider2D khác.
    /// </summary>
    /// <param name="other">Collider của đối tượng đã va chạm với đạn.</param>
    void OnTriggerEnter2D(Collider2D other)
    {
        // Kiểm tra xem đối tượng va chạm có Tag (nhãn) là "Asteroid" hay không.
        if (other.CompareTag("Asteroid"))
        {
            // Nếu va chạm với thiên thạch:

            // 1. Hủy GameObject của thiên thạch (other.gameObject).
            Destroy(other.gameObject);

            // 2. Hủy chính viên đạn này (gameObject) vì nó đã trúng mục tiêu.
            Destroy(gameObject);
        }

        // Bạn có thể thêm các trường hợp khác ở đây, ví dụ:
        // else if (other.CompareTag("Enemy"))
        // {
        //     // Trừ máu Enemy...
        //     Destroy(gameObject); // Hủy đạn
        // }
    }
}
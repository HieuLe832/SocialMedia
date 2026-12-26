type ChangelogProps = {
  openView: (view: "rabbit" | "concurrency", scenario?: "workers") => void;
};

export function Changelog({ openView }: ChangelogProps) {
  return (
    <section className="system-panel system-changelog">
      <div className="system-section-heading">
        <h2>Nhật ký thay đổi</h2>
        <time dateTime="2026-12-26">26/12/2026</time>
      </div>
      <article aria-labelledby="change-outbox">
        <h3 id="change-outbox">Hai worker chia nhau gửi thông báo</h3>
        <ul className="system-change-details">
          <li>
            Trước đây, hai máy chủ API có thể cùng lấy 50 thông báo đầu tiên.
            Nếu còn một thông báo thứ 51, cả hai đều để nó chờ.
          </li>
          <li>
            Giờ PostgreSQL cho mỗi worker giữ một lô trong 30 giây. Thử xem ai
            gửi thông báo thứ 51 và ai tiếp quản nếu một worker dừng đột ngột.
          </li>
        </ul>
        <button
          className="btn primary"
          onClick={() => openView("rabbit", "workers")}
        >
          Xem hai worker chia việc
        </button>
      </article>
      <article aria-labelledby="change-rabbitmq">
        <h3 id="change-rabbitmq">Cập nhật chuông thông báo qua RabbitMQ</h3>
        <ul className="system-change-details">
          <li>
            Khi có lượt thích mới, RabbitMQ chuyển sự kiện đến máy chủ API. Qua
            SignalR, máy chủ yêu cầu trình duyệt tải lại số chưa đọc ngay, không
            cần chờ đến kỳ kiểm tra 30 giây.
          </li>
          <li>
            Nếu RabbitMQ mất kết nối thì sao? Với{" "}
            <strong>Transactional Outbox</strong>, PostgreSQL lưu thông báo và
            cờ chờ gửi trong cùng giao dịch. Khi kết nối trở lại, tiến trình nền
            có thể gửi tiếp.
          </li>
          <li>
            Thử tình huống gửi trùng để xem vì sao hai tín hiệu cho cùng một
            lượt thích chỉ làm số chưa đọc tăng một lần.
          </li>
        </ul>
        <button className="btn primary" onClick={() => openView("rabbit")}>
          Xem minh họa RabbitMQ
        </button>
      </article>
      <article aria-labelledby="change-concurrency">
        <h3 id="change-concurrency">Thêm thí nghiệm xử lý đồng thời</h3>
        <ul className="system-change-details">
          <li>
            So sánh ba cách tăng bộ đếm với 2, 4 hoặc 8 tác vụ. Xem thời gian và
            giá trị trước, sau của từng phép cộng.
          </li>
          <li>
            Đọc bài giải thích mã C# và cách PostgreSQL ngăn một người thích
            cùng một bài nhiều lần.
          </li>
          <li>
            Thêm <code>POST /api/v1/system/concurrency</code>. Bạn có thể chạy
            khi chưa đăng nhập. Thí nghiệm không thay đổi bài viết, lượt thích
            hay thông báo.
          </li>
        </ul>
        <button className="btn primary" onClick={() => openView("concurrency")}>
          Mở thí nghiệm
        </button>
      </article>
    </section>
  );
}

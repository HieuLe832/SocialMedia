import { useState } from "react";
import { useMutation } from "@tanstack/react-query";
import { ApiError } from "../api/client";
import {
  runConcurrencyLab,
  type ConcurrencyResult,
  type CounterRun,
} from "../api/concurrency";
import { MachIcon } from "../components/MachIcon";
import "./system-concurrency.css";

const modes = [
  ["sequential", "Tuần tự", "Từng tác vụ đợi lượt trước ghi xong."],
  [
    "unsafe",
    "Đồng thời · Ghi đè",
    "Mỗi tác vụ cộng vào giá trị đã đọc trước khi chờ.",
  ],
  [
    "atomic",
    "Đồng thời · Nguyên tử",
    "Mỗi tác vụ tăng trực tiếp giá trị hiện tại.",
  ],
] as const;

function duration(run: CounterRun) {
  return Math.max(...run.steps.map((step) => step.endMs));
}

function Comparison({ result }: { result: ConcurrencyResult }) {
  const scale = Math.max(...modes.map(([key]) => duration(result[key])));
  const workers = result.sequential.steps.length;
  return (
    <>
      <div className="counter-comparison">
        {modes.map(([key, label, description]) => {
          const run = result[key];
          return (
            <section
              className={`counter-run counter-${key}`}
              key={key}
              aria-label={label}
            >
              <h3>{label}</h3>
              <div className="counter-total">
                <strong>
                  {run.count} / {workers}
                </strong>
                <span>{Math.round(duration(run))} ms</span>
              </div>
              <ol>
                {run.steps.map(({ startMs, endMs, before, after }, i) => (
                  <li key={i}>
                    <span>#{i + 1}</span>
                    <div
                      className="counter-track"
                      role="img"
                      aria-label={`Từ ${startMs.toFixed(1)} đến ${endMs.toFixed(1)} ms`}
                      title={`${startMs.toFixed(1)} – ${endMs.toFixed(1)} ms`}
                    >
                      <div
                        style={{
                          marginLeft: `${(100 * startMs) / scale}%`,
                          width: `${(100 * (endMs - startMs)) / scale}%`,
                        }}
                      />
                    </div>
                    <code>
                      {before} → {after}
                    </code>
                  </li>
                ))}
              </ol>
              <p>{description}</p>
            </section>
          );
        })}
      </div>
      <p className="counter-caption">
        Mỗi thanh là một tác vụ. Ba biểu đồ dùng chung thang thời gian từ 0 đến{" "}
        {Math.round(scale)} ms. Các số bên phải cho biết giá trị dùng để cộng và
        kết quả ghi.
      </p>
    </>
  );
}

export function ConcurrencyLab() {
  const [workers, setWorkers] = useState(4);
  const run = useMutation({ mutationFn: runConcurrencyLab, retry: false });
  return (
    <>
      <section className="system-panel counter-lab">
        <div className="system-section-heading">
          <div>
            <h2>
              <MachIcon name="probe" size={26} /> Cùng tăng một bộ đếm
            </h2>
            <p>
              Mỗi tác vụ cộng 1. Máy chủ chạy ba cách, mỗi cách bắt đầu từ 0 và
              chỉ dùng bộ nhớ riêng.
            </p>
          </div>
          <div className="counter-controls">
            <div
              role="group"
              aria-label="Số tác vụ"
              className="system-flow-options"
            >
              {[2, 4, 8].map((n) => (
                <button
                  key={n}
                  aria-pressed={n === workers}
                  disabled={run.isPending}
                  onClick={() => {
                    if (n !== workers) {
                      setWorkers(n);
                      run.reset();
                    }
                  }}
                >
                  {n} tác vụ
                </button>
              ))}
            </div>
            <button
              className="btn primary"
              disabled={run.isPending}
              onClick={() => run.mutate(workers)}
            >
              {run.isPending ? "Đang chạy…" : "Chạy thí nghiệm"}
            </button>
          </div>
        </div>
        <p role="status" className="counter-status">
          {run.isIdle &&
            `Nếu cả ${workers} tác vụ đều đọc được số 0 rồi mới ghi, bộ đếm sẽ dừng ở số nào?`}
          {run.isPending &&
            "Máy chủ đang đo thời gian và ghi lại từng phép cộng…"}
          {run.data &&
            `Mất ${workers - run.data.unsafe.count} lượt tăng khi ghi đè. Với phép tăng nguyên tử, bộ đếm đạt ${run.data.atomic.count} sau ${workers} lượt.`}
        </p>
        {run.isError && (
          <p role="alert">
            {run.error instanceof ApiError && run.error.retryAfterSeconds
              ? `Bạn đã chạy quá nhiều lần. Vui lòng thử lại sau ${run.error.retryAfterSeconds} giây.`
              : "Không thể chạy thí nghiệm. Vui lòng thử lại."}
          </p>
        )}
        {run.data && <Comparison result={run.data} />}
      </section>
      <ConcurrencyArticle />
    </>
  );
}

export function Changelog({ openLab }: { openLab: () => void }) {
  return (
    <section className="system-panel">
      <div className="system-section-heading">
        <h2>Nhật ký thay đổi</h2>
        <time dateTime="2026-12-26">26/12/2026</time>
      </div>
      <h3>Thêm thí nghiệm xử lý đồng thời</h3>
      <ul className="counter-changes">
        <li>
          So sánh ba cách tăng bộ đếm với 2, 4 hoặc 8 tác vụ. Xem thời gian và
          giá trị trước, sau của từng phép cộng.
        </li>
        <li>
          Đọc bài giải thích mã C# và cách PostgreSQL ngăn một người thích cùng
          một bài nhiều lần.
        </li>
        <li>
          Thêm <code>POST /api/v1/system/concurrency</code>. Bạn có thể chạy khi
          chưa đăng nhập. Thí nghiệm không thay đổi bài viết, lượt thích hay
          thông báo.
        </li>
      </ul>
      <button className="btn primary" onClick={openLab}>
        Mở thí nghiệm
      </button>
    </section>
  );
}

function ConcurrencyArticle() {
  return (
    <article
      className="system-panel counter-article"
      aria-labelledby="counter-title"
    >
      <header>
        <h2 id="counter-title">Vì sao cộng 1 bốn lần mà kết quả vẫn là 1?</h2>
        <p>
          Thử chọn 4 tác vụ. Nhìn vào hai biểu đồ đồng thời. Các thanh đều chồng
          lên nhau, nhưng chỉ một cách đếm đủ. Điều gì xảy ra trong khoảng thời
          gian đó?
        </p>
      </header>
      <section>
        <div>
          <h3>1. Đọc biểu đồ như một dòng thời gian</h3>
          <p>
            Một lần bấm gửi một yêu cầu HTTP đến{" "}
            <code>ConcurrencyController.Run</code>. Trong{" "}
            <code>ConcurrencyLab.cs</code>, mỗi tác vụ chờ 80 ms để mô phỏng
            thời gian đợi dữ liệu. Chạy tuần tự thì bốn lần chờ nối đuôi nhau,
            mất khoảng 320 ms. Chạy đồng thời thì các lần chờ có thể trùng nhau,
            nên tổng thời gian thường gần 80 ms.
          </p>
          <p>
            Đó là <strong>xử lý đồng thời (concurrency)</strong>. Nhiều việc
            đang diễn ra trong cùng một khoảng thời gian. Một lõi CPU cũng làm
            được điều này. Muốn kết luận mã chạy song song trên nhiều lõi, ta
            cần thêm dữ liệu về CPU.
          </p>
        </div>
        <div>
          <pre>
            <code>{`// Mỗi lần đo tạo một cổng riêng
var ready = new TaskCompletionSource(
    TaskCreationOptions.RunContinuationsAsynchronously);

// Tuần tự
ready.SetResult();
for (var i = 0; i < workers; i++)
    steps[i] = await IncrementAsync();

// Hoặc chạy đồng thời với cổng mới
var tasks = Enumerable.Range(0, workers)
    .Select(_ => IncrementAsync()).ToArray();
ready.SetResult();
steps = await Task.WhenAll(tasks);`}</code>
          </pre>
          <p>
            <code>ready.SetResult()</code> mở cổng cho những tác vụ đang đợi ở{" "}
            <code>await ready.Task</code>. Ở cách chạy đồng thời,{" "}
            <code>ToArray()</code> khởi động từng tác vụ trước khi cổng mở.{" "}
            <code>Task.WhenAll</code> chỉ đợi chúng hoàn thành. Nó không khóa bộ
            đếm.
          </p>
        </div>
      </section>
      <section>
        <div>
          <h3>2. Tìm phép cộng bị mất</h3>
          <p>
            A đọc 0 rồi tạm dừng. B cũng đọc 0. Khi A ghi 1, bản sao mà B đang
            giữ vẫn là 0. B tính đúng 0 + 1 rồi ghi 1 lên chính số 1 mà A vừa
            ghi. Cả hai đều hoàn thành, bộ đếm chỉ tăng một lần. Đó là lỗi{" "}
            <strong>mất cập nhật (lost update)</strong>.
          </p>
          <p>
            Nếu B đọc sau khi A ghi, kết quả sẽ là 2. Khi kết quả phụ thuộc vào
            thứ tự như vậy, ta có một{" "}
            <strong>điều kiện tranh chấp (race condition)</strong>. Thí nghiệm
            cố ý giữ mọi tác vụ ở cổng sau bước đọc để bạn luôn thấy tình huống
            xấu này.
          </p>
        </div>
        <pre>
          <code>{`// Cách ghi đè trong IncrementAsync
var snapshot = counter;
await ready.Task;
await Task.Delay(80, cancellationToken);
counter = snapshot + 1;

// A đọc 0   B đọc 0
// A ghi 1   B ghi 1`}</code>
        </pre>
      </section>
      <section>
        <div>
          <h3>3. Giữ phần chờ đồng thời, sửa bước ghi</h3>
          <p>
            <code>Interlocked.Increment</code> gộp đọc, cộng và ghi thành một
            thao tác nguyên tử trên cùng biến. Mỗi lần gọi nhận về giá trị mới
            riêng. Tìm dòng kết thúc bằng 1 trong cột nguyên tử. Tác vụ đó đã
            tăng bộ đếm đầu tiên, dù số thứ tự của nó có thể khác 1.
          </p>
          <p>
            Hãy chạy lại với 8 tác vụ. Kiểm tra xem kết quả nào thay đổi, kết
            quả nào vẫn đúng. Thời gian do <code>Stopwatch</code> đo trên máy
            chủ có cả độ trễ mô phỏng, nên không dùng để dự đoán tốc độ của bảng
            tin.
          </p>
        </div>
        <pre>
          <code>{`// Sau khi chờ, dùng giá trị hiện tại
var value = Interlocked.Increment(ref counter);

// Trước → sau của chính phép tăng này
// value - 1 → value`}</code>
        </pre>
      </section>
      <section>
        <div>
          <h3>4. Năm yêu cầu thích bài thì sao?</h3>
          <p>
            Nếu năm người khác nhau cùng thích một bài, ta muốn thêm năm lượt.
            Nếu một người gửi lại cùng yêu cầu năm lần, ta chỉ muốn thêm một
            lượt. Tính chất gửi lại vẫn cho cùng trạng thái gọi là{" "}
            <strong>idempotency</strong>.
          </p>
          <p>
            Một biến trong bộ nhớ chỉ thuộc một tiến trình. Trong ứng dụng,{" "}
            <code>AppDbContext.cs</code> đặt khóa chính trên cặp bài viết và
            người dùng. Dù yêu cầu tới các máy chủ khác nhau, PostgreSQL chỉ cho
            phép một dòng cho mỗi cặp. <code>EfPostLikes.LikeAsync</code> chỉ xử
            lý thông báo khi chèn được dòng mới, trong cùng giao dịch.
          </p>
        </div>
        <div>
          <pre>
            <code>{`-- EfPostLikes.cs
INSERT INTO "PostLikes" ("PostId", "UserId", "CreatedAt")
VALUES ({postId}, {viewerId}, {now})
ON CONFLICT ("PostId", "UserId") DO NOTHING`}</code>
          </pre>
          <p>
            Trong <code>PostTests.cs</code>, tìm{" "}
            <code>
              Concurrent_likes_are_idempotent_and_lists_show_viewer_state
            </code>
            . Bob gửi đồng thời năm yêu cầu thích bài của Alice. Cả năm đều trả
            HTTP 204. Bài kiểm thử còn đếm số dòng trong cơ sở dữ liệu để xác
            nhận chỉ có một lượt thích và một thông báo.
          </p>
        </div>
      </section>
    </article>
  );
}

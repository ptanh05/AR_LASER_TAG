using System;
using System.Collections;
using UnityEngine;

namespace ARLaserTag.AR
{
    /// <summary>
    /// Chạy một <see cref="IEnumerator"/> đến hết, không phụ thuộc vào component nào.
    /// <para>
    /// Cần cho <c>ARSession.CheckAvailability</c> và <c>ARSession.Install</c>: hai hàm này đặt trạng thái
    /// tĩnh "đang kiểm tra" hoặc "đang cài" rồi mới chờ. Nếu coroutine bị dừng giữa chừng vì component
    /// bị tắt, trạng thái đó kẹt lại và mọi lần gọi sau chờ mãi mãi.
    /// </para>
    /// </summary>
    internal sealed class DetachedRoutine
    {
        public bool IsDone { get; private set; }

        /// <summary>Lỗi làm routine dừng sớm; null nếu chạy hết bình thường.</summary>
        public Exception Error { get; private set; }

        public static DetachedRoutine Start(IEnumerator routine)
        {
            if (routine == null) throw new ArgumentNullException(nameof(routine));

            var detached = new DetachedRoutine();
            detached.Run(routine);
            return detached;
        }

        private async void Run(IEnumerator routine)
        {
            try
            {
                await Drive(routine);
            }
            catch (Exception ex)
            {
                Error = ex;
                // Huỷ do thoát ứng dụng hoặc thoát Play Mode là bình thường, không cần ghi log.
                if (!(ex is OperationCanceledException))
                    Debug.LogWarning($"[ARLT] Tác vụ AR dừng vì lỗi: {ex.Message}");
            }
            finally
            {
                IsDone = true;
            }
        }

        // CustomYieldInstruction (gồm cả Promise của AR Foundation) cũng là IEnumerator nên chạy được qua đây.
        // Các lệnh chờ khác như WaitForSeconds chỉ được tính là chờ một khung hình.
        private static async Awaitable Drive(IEnumerator routine)
        {
            while (routine.MoveNext())
            {
                if (routine.Current is IEnumerator nested)
                    await Drive(nested);
                else
                    await Awaitable.NextFrameAsync(Application.exitCancellationToken);
            }
        }
    }
}

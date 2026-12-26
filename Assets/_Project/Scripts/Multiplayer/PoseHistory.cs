using UnityEngine;

namespace ARLaserTag.Multiplayer
{
    /// <summary>
    /// Các vị trí gần đây của một người kèm giờ chủ phòng. Máy khách dùng để hiện chuyển động mượt,
    /// chủ phòng dùng để biết người bắn đã nhìn thấy đối thủ ở đâu.
    /// </summary>
    public sealed class PoseHistory
    {
        private readonly double[] _times;
        private readonly Pose[] _poses;
        private int _next;

        public PoseHistory(int capacity = 48)
        {
            _times = new double[capacity];
            _poses = new Pose[capacity];
        }

        public int Count { get; private set; }
        public double LatestTime => _times[Index(Count - 1)];
        public Pose Latest => _poses[Index(Count - 1)];

        public void Clear() => Count = 0;

        /// <summary>Thêm một vị trí; gói tới muộn hoặc trùng giờ bị bỏ.</summary>
        public void Add(double time, Pose pose)
        {
            if (Count > 0 && time <= LatestTime) return;
            _times[_next] = time;
            _poses[_next] = pose;
            _next = (_next + 1) % _times.Length;
            if (Count < _times.Length) Count++;
        }

        /// <summary>Vị trí tại một thời điểm, nội suy giữa hai mẫu; ngoài khoảng đã biết thì lấy mẫu ở mép.</summary>
        public bool TrySample(double time, out Pose pose)
        {
            pose = Pose.identity;
            if (Count == 0) return false;

            for (int i = Count - 1; i >= 0; i--)
            {
                int older = Index(i);
                if (_times[older] > time) continue;
                if (i == Count - 1)
                {
                    pose = _poses[older];
                    return true;
                }
                int newer = Index(i + 1);
                float t = (float)((time - _times[older]) / (_times[newer] - _times[older]));
                pose = new Pose(
                    Vector3.Lerp(_poses[older].position, _poses[newer].position, t),
                    Quaternion.Slerp(_poses[older].rotation, _poses[newer].rotation, t));
                return true;
            }
            pose = _poses[Index(0)];
            return true;
        }

        private int Index(int age) => (_next - Count + age + _times.Length) % _times.Length;
    }
}

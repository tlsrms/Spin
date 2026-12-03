namespace Spin.Rhythm
{
    public static class SweepGeometry
    {
        public static double AngleDegrees(double time, double secondsPerRevolution)
            => 90.0 - time % secondsPerRevolution / secondsPerRevolution * 360.0;
    }
}

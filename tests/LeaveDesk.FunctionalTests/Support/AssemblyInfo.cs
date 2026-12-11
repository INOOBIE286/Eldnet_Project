// All fixtures share one Leave Desk database and the sign-in rate limit (12 per minute),
// so the suite runs sequentially.
[assembly: LevelOfParallelism(1)]
[assembly: NonParallelizable]

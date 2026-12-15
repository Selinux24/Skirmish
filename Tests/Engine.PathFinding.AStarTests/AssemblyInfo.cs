// AStarQuery keeps a static path cache shared across all tests (touched by both
// AStarQueryTests and GridTests), so the suite runs fully sequentially to avoid
// races on that shared state. No Parallelize attribute is applied on purpose.
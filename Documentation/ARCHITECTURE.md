# Runtime boundaries
RoadGraph owns bidirectional adjacency and invalidates cached paths on closure. Dispatch owns a serializable Company and runs at 10 Hz. Routes are derived from the current intersection and destination. A single scheduler drives demand, nearest pickup assignment, dwell times, movement and settlement. Economy computes integer amounts. The simulation uses no engine APIs.

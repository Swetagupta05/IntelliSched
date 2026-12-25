# Algorithm & Data Structure Complexity Analysis (`ALGORITHM_ANALYSIS.md`)

## 1. Custom Data Structures

### `BinaryHeap<T, Compare>` (`engine/include/intellisched/binary_heap.hpp`)
- **Structure**: Array-backed binary heap (`std::vector<T>`).
- **Operations**:
  - `push()`: $O(\log n)$ worst-case.
  - `pop()`: $O(\log n)$ worst-case.
  - `top()`: $O(1)$.
  - `heapify(vector)` (Floyd's bottom-up): $O(n)$ time, $O(1)$ auxiliary space.
- **Usage**: Powers `SJF`, `PRIORITY`, and `EDF` ready-job selection.

### `RingQueue<T>` (`engine/include/intellisched/queue.hpp`)
- **Structure**: Circular buffer with power-of-two capacity doubling.
- **Operations**: `enqueue()` amortized $O(1)$ (worst-case $O(n)$ on resize), `dequeue()` $O(1)$, `front()` $O(1)$.
- **Usage**: Powers `ROUND_ROBIN` FIFO ready queue.

### `DependencyGraph` (`engine/include/intellisched/dependency_graph.hpp`)
- **Algorithm**: Kahn's BFS-based topological sort.
- **Why Kahn's over DFS**: Explicitly tracks `in_degree` per node, making cycle detection ($|\text{sorted}| < V$) and dependency-readiness propagation natural without recursion stack overflow risk on deep DAGs.
- **Complexity**: $O(V + E)$ time, $O(V + E)$ space.

## 2. Scheduling Algorithms

| Algorithm | Selection Criterion | Time Complexity | Space | Strengths / Trade-offs |
|---|---|---|---|---|
| **FCFS** | Earliest `(readyTime, arrivalTime, id)` | $O(n \log n + E)$ | $O(n + E)$ | Simple, starvation-free; suffers from convoy effect. |
| **SJF** | Shortest `burstDuration` | $O(n \log n + E)$ | $O(n + E)$ | Optimal average waiting time for non-preemptive batch jobs; can starve long jobs. |
| **PRIORITY** | Lowest numeric `priority` | $O(n \log n + E)$ | $O(n + E)$ | Honors business urgency; can starve low-priority jobs without aging. |
| **ROUND_ROBIN** | Time-sliced FIFO (`timeQuantum`) | $O(\sum \lceil b_i / q \rceil + n \log n + E)$ | $O(n + E)$ | Bounded response time and fair CPU sharing; higher context-switch overhead if $q$ is too small. |
| **EDF** | Earliest `deadline` | $O(n \log n + E)$ | $O(n + E)$ | Minimizes deadline misses when feasible; tracks `deadlineMissed` when overloaded. |

## 3. Metric Formulas
- **Turnaround Time**: $T_{\text{turnaround}} = T_{\text{completion}} - T_{\text{arrival}}$
- **Waiting Time**: $T_{\text{waiting}} = T_{\text{turnaround}} - T_{\text{burst}}$
- **Response Time**: $T_{\text{response}} = T_{\text{first\_start}} - T_{\text{arrival}}$
- **Throughput**: $\text{Throughput} = \frac{N_{\text{completed}}}{\text{ActiveSpan}}$ (guarded against division by zero)

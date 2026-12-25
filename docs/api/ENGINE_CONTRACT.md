# C++20 Scheduling Engine JSON Contract (v1.0)

## Transport
- **Invocation**: `intellisched_engine` (reads UTF-8 JSON from `stdin`, writes UTF-8 JSON to `stdout`, diagnostics to `stderr`).
- **Exit Codes**:
  - `0`: Success (`status: "success"`).
  - `1`: Validation or domain error (e.g., cycle in dependencies, negative duration, invalid algorithm) — returns structured JSON error on `stdout`.
  - `2`: Malformed JSON or I/O error.

## Request Schema (`v1.0`)
```json
{
  "contractVersion": "1.0",
  "algorithm": "FCFS | SJF | PRIORITY | ROUND_ROBIN | EDF",
  "timeQuantum": 4,
  "jobs": [
    {
      "id": "job-101",
      "name": "ETL Pipeline",
      "arrivalTime": 0,
      "burstDuration": 8,
      "priority": 2,
      "deadline": 20,
      "preemptible": false,
      "requiredCapabilities": ["gpu", "high-mem"],
      "dependencies": ["job-100"]
    }
  ],
  "resources": [
    {
      "id": "res-01",
      "name": "Compute Node A",
      "capabilities": ["gpu", "high-mem", "ssd"],
      "availableFrom": 0,
      "availableUntil": 1000
    }
  ]
}
```

### Field Rules
- `contractVersion`: Must be `"1.0"`.
- `algorithm`: Case-insensitive enum (`FCFS`, `SJF`, `PRIORITY`, `ROUND_ROBIN`, `EDF`).
- `timeQuantum`: Required integer `> 0` when `algorithm` is `ROUND_ROBIN`.
- `jobs`: Array of job objects. `id` must be non-empty and unique. `arrivalTime >= 0`, `burstDuration > 0`, `priority >= 0`, `deadline >= arrivalTime` (or `0` if no deadline).
- `resources`: Optional array; if provided, the engine performs capability-aware and availability-aware resource assignment alongside scheduling.

## Response Schema (`v1.0`)
```json
{
  "contractVersion": "1.0",
  "status": "success",
  "algorithm": "SJF",
  "schedule": [
    {
      "jobId": "job-101",
      "resourceId": "res-01",
      "startTime": 0,
      "endTime": 8,
      "waitingTime": 0,
      "turnaroundTime": 8,
      "responseTime": 0,
      "deadlineMissed": false
    }
  ],
  "metrics": {
    "totalJobs": 1,
    "completedJobs": 1,
    "averageWaitingTime": 0.0,
    "averageTurnaroundTime": 8.0,
    "averageResponseTime": 0.0,
    "makespan": 8,
    "throughput": 0.125,
    "deadlineMisses": 0,
    "cpuUtilization": 100.0
  },
  "warnings": []
}
```

## Error Response Schema
```json
{
  "contractVersion": "1.0",
  "status": "error",
  "error": {
    "code": "DEPENDENCY_CYCLE",
    "message": "Cyclic dependency detected involving job-101"
  }
}
```

#pragma once

#include <cstdint>
#include <stdexcept>
#include <string>
#include <vector>

namespace intellisched {

enum class Algorithm {
    FCFS,
    SJF,
    PRIORITY,
    ROUND_ROBIN,
    EDF
};

struct Job {
    std::string id;
    std::string name;
    std::int64_t arrival_time{0};
    std::int64_t burst_duration{0};
    std::int32_t priority{0};
    std::int64_t deadline{0};  // 0 means no explicit deadline
    bool preemptible{false};
    std::vector<std::string> required_capabilities;
    std::vector<std::string> dependencies;
};

struct Resource {
    std::string id;
    std::string name;
    std::vector<std::string> capabilities;
    std::int64_t available_from{0};
    std::int64_t available_until{0};  // 0 means unbounded
};

struct ScheduleRequest {
    std::string contract_version{"1.0"};
    Algorithm algorithm{Algorithm::FCFS};
    std::int64_t time_quantum{4};
    std::vector<Job> jobs;
    std::vector<Resource> resources;
};

struct ScheduledItem {
    std::string job_id;
    std::string resource_id;
    std::int64_t start_time{0};
    std::int64_t end_time{0};
    std::int64_t waiting_time{0};
    std::int64_t turnaround_time{0};
    std::int64_t response_time{0};
    bool deadline_missed{false};
};

struct SchedulingMetrics {
    std::size_t total_jobs{0};
    std::size_t completed_jobs{0};
    double average_waiting_time{0.0};
    double average_turnaround_time{0.0};
    double average_response_time{0.0};
    std::int64_t makespan{0};
    double throughput{0.0};
    std::size_t deadline_misses{0};
    double cpu_utilization{0.0};
};

struct ScheduleResponse {
    std::string contract_version{"1.0"};
    std::string status{"success"};
    Algorithm algorithm{Algorithm::FCFS};
    std::vector<ScheduledItem> schedule;
    SchedulingMetrics metrics;
    std::vector<std::string> warnings;
    std::string error_code;
    std::string error_message;
};

class ValidationException : public std::runtime_error {
public:
    ValidationException(std::string code, const std::string& message)
        : std::runtime_error(message), code_(std::move(code)) {}

    [[nodiscard]] const std::string& code() const noexcept { return code_; }

private:
    std::string code_;
};

}  // namespace intellisched

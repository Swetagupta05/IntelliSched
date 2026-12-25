#include "intellisched/json_codec.hpp"
#include "intellisched/scheduler.hpp"
#include <nlohmann/json.hpp>

namespace intellisched {

using json = nlohmann::json;

ScheduleRequest JsonCodec::decode_request(const std::string& json_text) {
    json j = json::parse(json_text);
    if (!j.is_object()) {
        throw ValidationException("INVALID_JSON", "Root JSON value must be an object");
    }

    ScheduleRequest req;
    req.contract_version = j.value("contractVersion", "1.0");
    req.algorithm = parse_algorithm(j.value("algorithm", "FCFS"));
    req.time_quantum = j.value("timeQuantum", static_cast<std::int64_t>(4));

    if (j.contains("jobs")) {
        if (!j["jobs"].is_array()) {
            throw ValidationException("INVALID_JOBS", "'jobs' must be an array");
        }
        for (const auto& item : j["jobs"]) {
            Job job;
            job.id = item.value("id", "");
            job.name = item.value("name", "");
            job.arrival_time = item.value("arrivalTime", static_cast<std::int64_t>(0));
            job.burst_duration = item.value("burstDuration", static_cast<std::int64_t>(0));
            job.priority = item.value("priority", 0);
            job.deadline = item.value("deadline", static_cast<std::int64_t>(0));
            job.preemptible = item.value("preemptible", false);
            if (item.contains("requiredCapabilities") && item["requiredCapabilities"].is_array()) {
                job.required_capabilities = item["requiredCapabilities"].get<std::vector<std::string>>();
            }
            if (item.contains("dependencies") && item["dependencies"].is_array()) {
                job.dependencies = item["dependencies"].get<std::vector<std::string>>();
            }
            req.jobs.push_back(std::move(job));
        }
    }

    if (j.contains("resources")) {
        if (!j["resources"].is_array()) {
            throw ValidationException("INVALID_RESOURCES", "'resources' must be an array");
        }
        for (const auto& item : j["resources"]) {
            Resource res;
            res.id = item.value("id", "");
            res.name = item.value("name", "");
            res.available_from = item.value("availableFrom", static_cast<std::int64_t>(0));
            res.available_until = item.value("availableUntil", static_cast<std::int64_t>(0));
            if (item.contains("capabilities") && item["capabilities"].is_array()) {
                res.capabilities = item["capabilities"].get<std::vector<std::string>>();
            }
            req.resources.push_back(std::move(res));
        }
    }

    return req;
}

std::string JsonCodec::encode_response(const ScheduleResponse& response) {
    json schedule_arr = json::array();
    for (const auto& item : response.schedule) {
        schedule_arr.push_back({
            {"jobId", item.job_id},
            {"resourceId", item.resource_id},
            {"startTime", item.start_time},
            {"endTime", item.end_time},
            {"waitingTime", item.waiting_time},
            {"turnaroundTime", item.turnaround_time},
            {"responseTime", item.response_time},
            {"deadlineMissed", item.deadline_missed}
        });
    }

    json out = {
        {"contractVersion", response.contract_version},
        {"status", response.status},
        {"algorithm", to_string(response.algorithm)},
        {"schedule", schedule_arr},
        {"metrics", {
            {"totalJobs", response.metrics.total_jobs},
            {"completedJobs", response.metrics.completed_jobs},
            {"averageWaitingTime", response.metrics.average_waiting_time},
            {"averageTurnaroundTime", response.metrics.average_turnaround_time},
            {"averageResponseTime", response.metrics.average_response_time},
            {"makespan", response.metrics.makespan},
            {"throughput", response.metrics.throughput},
            {"deadlineMisses", response.metrics.deadline_misses},
            {"cpuUtilization", response.metrics.cpu_utilization}
        }},
        {"warnings", response.warnings}
    };
    return out.dump();
}

std::string JsonCodec::encode_error(const std::string& code, const std::string& message) {
    json out = {
        {"contractVersion", "1.0"},
        {"status", "error"},
        {"error", {
            {"code", code},
            {"message", message}
        }}
    };
    return out.dump();
}

}  // namespace intellisched

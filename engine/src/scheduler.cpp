#include "intellisched/scheduler.hpp"
#include "intellisched/binary_heap.hpp"
#include "intellisched/dependency_graph.hpp"
#include "intellisched/queue.hpp"

#include <algorithm>
#include <cctype>
#include <limits>
#include <unordered_map>
#include <unordered_set>

namespace intellisched {

namespace {

bool has_all_capabilities(const Resource& res, const std::vector<std::string>& required) {
    if (required.empty()) {
        return true;
    }
    for (const auto& req : required) {
        if (std::find(res.capabilities.begin(), res.capabilities.end(), req) == res.capabilities.end()) {
            return false;
        }
    }
    return true;
}

std::string to_upper(std::string s) {
    for (char& c : s) {
        c = static_cast<char>(std::toupper(static_cast<unsigned char>(c)));
    }
    return s;
}

struct JobRuntime {
    std::size_t index{0};
    std::int64_t remaining{0};
    std::int64_t earliest_ready{0};
    std::int64_t first_start{-1};
    std::int64_t completion{0};
    std::size_t unmet_deps{0};
    bool scheduled{false};
};

}  // namespace

std::string to_string(Algorithm algo) {
    switch (algo) {
        case Algorithm::FCFS: return "FCFS";
        case Algorithm::SJF: return "SJF";
        case Algorithm::PRIORITY: return "PRIORITY";
        case Algorithm::ROUND_ROBIN: return "ROUND_ROBIN";
        case Algorithm::EDF: return "EDF";
    }
    return "FCFS";
}

Algorithm parse_algorithm(const std::string& value) {
    const std::string upper = to_upper(value);
    if (upper == "FCFS") return Algorithm::FCFS;
    if (upper == "SJF") return Algorithm::SJF;
    if (upper == "PRIORITY") return Algorithm::PRIORITY;
    if (upper == "ROUND_ROBIN" || upper == "RR") return Algorithm::ROUND_ROBIN;
    if (upper == "EDF") return Algorithm::EDF;
    throw ValidationException("INVALID_ALGORITHM", "Unsupported scheduling algorithm: " + value);
}

ScheduleResponse Scheduler::execute(const ScheduleRequest& request) const {
    if (request.contract_version != "1.0") {
        throw ValidationException("UNSUPPORTED_CONTRACT", "Unsupported contractVersion: " + request.contract_version);
    }

    if (request.algorithm == Algorithm::ROUND_ROBIN && request.time_quantum <= 0) {
        throw ValidationException("INVALID_QUANTUM", "Round Robin requires timeQuantum > 0");
    }

    ScheduleResponse response;
    response.contract_version = request.contract_version;
    response.algorithm = request.algorithm;

    if (request.jobs.empty()) {
        response.status = "success";
        return response;
    }

    // Validate jobs and build dependency graph
    DependencyGraph dep_graph;
    std::unordered_map<std::string, std::size_t> id_to_idx;
    for (std::size_t i = 0; i < request.jobs.size(); ++i) {
        const auto& job = request.jobs[i];
        if (job.id.empty()) {
            throw ValidationException("INVALID_JOB_ID", "Job id must not be empty");
        }
        if (!id_to_idx.emplace(job.id, i).second) {
            throw ValidationException("DUPLICATE_JOB_ID", "Duplicate job id: " + job.id);
        }
        if (job.arrival_time < 0) {
            throw ValidationException("INVALID_ARRIVAL_TIME", "Job '" + job.id + "' has negative arrivalTime");
        }
        if (job.burst_duration <= 0) {
            throw ValidationException("INVALID_DURATION", "Job '" + job.id + "' must have burstDuration > 0");
        }
        if (job.priority < 0) {
            throw ValidationException("INVALID_PRIORITY", "Job '" + job.id + "' has negative priority");
        }
        if (job.deadline > 0 && job.deadline < job.arrival_time) {
            throw ValidationException("INVALID_DEADLINE", "Job '" + job.id + "' has deadline < arrivalTime");
        }
        dep_graph.add_node(job.id);
    }

    std::vector<std::vector<std::size_t>> dependents(request.jobs.size());
    std::vector<JobRuntime> runtime(request.jobs.size());

    for (std::size_t i = 0; i < request.jobs.size(); ++i) {
        runtime[i].index = i;
        runtime[i].remaining = request.jobs[i].burst_duration;
        runtime[i].earliest_ready = request.jobs[i].arrival_time;
        for (const auto& dep_id : request.jobs[i].dependencies) {
            dep_graph.add_dependency(request.jobs[i].id, dep_id);
        }
    }

    const auto validation = dep_graph.validate_and_sort();
    if (!validation.valid) {
        throw ValidationException(validation.error_code, validation.error_message);
    }

    for (std::size_t i = 0; i < request.jobs.size(); ++i) {
        std::unordered_set<std::size_t> unique_deps;
        for (const auto& dep_id : request.jobs[i].dependencies) {
            std::size_t dep_idx = id_to_idx[dep_id];
            if (unique_deps.insert(dep_idx).second) {
                dependents[dep_idx].push_back(i);
                runtime[i].unmet_deps++;
            }
        }
    }

    // Track resource availability if resources are supplied
    std::vector<std::int64_t> resource_free_at;
    if (!request.resources.empty()) {
        resource_free_at.reserve(request.resources.size());
        for (const auto& res : request.resources) {
            resource_free_at.push_back(res.available_from);
        }
    }

    auto assign_resource = [&](std::size_t job_idx, std::int64_t ready_at, std::int64_t duration)
        -> std::pair<std::string, std::int64_t> {
        if (request.resources.empty()) {
            return {"default-cpu", ready_at};
        }
        std::int64_t best_start = std::numeric_limits<std::int64_t>::max();
        std::size_t best_res = std::numeric_limits<std::size_t>::max();
        for (std::size_t r = 0; r < request.resources.size(); ++r) {
            const auto& res = request.resources[r];
            if (!has_all_capabilities(res, request.jobs[job_idx].required_capabilities)) {
                continue;
            }
            const std::int64_t candidate_start = std::max(ready_at, resource_free_at[r]);
            if (res.available_until > 0 && candidate_start + duration > res.available_until) {
                continue;
            }
            if (candidate_start < best_start) {
                best_start = candidate_start;
                best_res = r;
            }
        }
        if (best_res == std::numeric_limits<std::size_t>::max()) {
            throw ValidationException(
                "NO_COMPATIBLE_RESOURCE",
                "No compatible available resource found for job '" + request.jobs[job_idx].id + "'"
            );
        }
        resource_free_at[best_res] = best_start + duration;
        return {request.resources[best_res].id, best_start};
    };

    const std::size_t n = request.jobs.size();
    std::int64_t current_time = 0;
    std::int64_t total_busy_time = 0;

    if (request.algorithm == Algorithm::ROUND_ROBIN) {
        RingQueue<std::size_t> ready_queue;
        std::vector<bool> enqueued(n, false);
        std::size_t completed = 0;

        auto enqueue_newly_ready = [&](std::int64_t up_to_time) {
            std::vector<std::size_t> newly_ready;
            for (std::size_t i = 0; i < n; ++i) {
                if (!enqueued[i] && runtime[i].unmet_deps == 0 && runtime[i].earliest_ready <= up_to_time) {
                    newly_ready.push_back(i);
                }
            }
            std::sort(newly_ready.begin(), newly_ready.end(), [&](std::size_t a, std::size_t b) {
                if (runtime[a].earliest_ready != runtime[b].earliest_ready) {
                    return runtime[a].earliest_ready < runtime[b].earliest_ready;
                }
                return request.jobs[a].id < request.jobs[b].id;
            });
            for (std::size_t idx : newly_ready) {
                enqueued[idx] = true;
                ready_queue.enqueue(idx);
            }
        };

        std::vector<std::string> assigned_res(n, "default-cpu");
        if (!request.resources.empty()) {
            for (std::size_t i = 0; i < n; ++i) {
                bool any_match = false;
                for (const auto& res : request.resources) {
                    if (has_all_capabilities(res, request.jobs[i].required_capabilities) &&
                        (res.available_until == 0 ||
                         std::max(request.jobs[i].arrival_time, res.available_from) + request.jobs[i].burst_duration <= res.available_until)) {
                        assigned_res[i] = res.id;
                        runtime[i].earliest_ready = std::max(runtime[i].earliest_ready, res.available_from);
                        any_match = true;
                        break;
                    }
                }
                if (!any_match) {
                    throw ValidationException(
                        "NO_COMPATIBLE_RESOURCE",
                        "No compatible available resource for job '" + request.jobs[i].id + "'"
                    );
                }
            }
        }

        enqueue_newly_ready(current_time);

        while (completed < n) {
            if (ready_queue.empty()) {
                std::int64_t next_ready = std::numeric_limits<std::int64_t>::max();
                for (std::size_t i = 0; i < n; ++i) {
                    if (!enqueued[i] && runtime[i].unmet_deps == 0) {
                        next_ready = std::min(next_ready, runtime[i].earliest_ready);
                    }
                }
                current_time = next_ready;
                enqueue_newly_ready(current_time);
                continue;
            }

            const std::size_t idx = ready_queue.dequeue();
            if (runtime[idx].first_start < 0) {
                runtime[idx].first_start = current_time;
            }

            const std::int64_t slice = std::min(request.time_quantum, runtime[idx].remaining);
            current_time += slice;
            total_busy_time += slice;
            runtime[idx].remaining -= slice;

            enqueue_newly_ready(current_time);

            if (runtime[idx].remaining == 0) {
                runtime[idx].completion = current_time;
                runtime[idx].scheduled = true;
                completed++;

                for (std::size_t dep_idx : dependents[idx]) {
                    runtime[dep_idx].unmet_deps--;
                    runtime[dep_idx].earliest_ready = std::max(
                        runtime[dep_idx].earliest_ready, current_time
                    );
                }
                enqueue_newly_ready(current_time);

                const auto& job = request.jobs[idx];
                ScheduledItem item;
                item.job_id = job.id;
                item.resource_id = assigned_res[idx];
                item.start_time = runtime[idx].first_start;
                item.end_time = runtime[idx].completion;
                item.turnaround_time = item.end_time - job.arrival_time;
                item.waiting_time = item.turnaround_time - job.burst_duration;
                item.response_time = runtime[idx].first_start - job.arrival_time;
                item.deadline_missed = (job.deadline > 0 && item.end_time > job.deadline);
                if (item.deadline_missed) {
                    response.warnings.push_back("Job '" + job.id + "' missed deadline " + std::to_string(job.deadline));
                }
                response.schedule.push_back(std::move(item));
            } else {
                ready_queue.enqueue(idx);
            }
        }
    } else {
        auto comparator = [&](std::size_t a, std::size_t b) {
            const auto& ja = request.jobs[a];
            const auto& jb = request.jobs[b];
            switch (request.algorithm) {
                case Algorithm::FCFS:
                    if (runtime[a].earliest_ready != runtime[b].earliest_ready)
                        return runtime[a].earliest_ready < runtime[b].earliest_ready;
                    if (ja.arrival_time != jb.arrival_time)
                        return ja.arrival_time < jb.arrival_time;
                    return ja.id < jb.id;
                case Algorithm::SJF:
                    if (ja.burst_duration != jb.burst_duration)
                        return ja.burst_duration < jb.burst_duration;
                    if (ja.arrival_time != jb.arrival_time)
                        return ja.arrival_time < jb.arrival_time;
                    return ja.id < jb.id;
                case Algorithm::PRIORITY:
                    if (ja.priority != jb.priority)
                        return ja.priority < jb.priority;
                    if (ja.arrival_time != jb.arrival_time)
                        return ja.arrival_time < jb.arrival_time;
                    return ja.id < jb.id;
                case Algorithm::EDF: {
                    const std::int64_t da = ja.deadline > 0 ? ja.deadline : std::numeric_limits<std::int64_t>::max();
                    const std::int64_t db = jb.deadline > 0 ? jb.deadline : std::numeric_limits<std::int64_t>::max();
                    if (da != db) return da < db;
                    if (ja.arrival_time != jb.arrival_time) return ja.arrival_time < jb.arrival_time;
                    return ja.id < jb.id;
                }
                case Algorithm::ROUND_ROBIN:
                    return ja.id < jb.id;
            }
            return ja.id < jb.id;
        };

        BinaryHeap<std::size_t, decltype(comparator)> heap(comparator);
        std::vector<bool> pushed(n, false);
        std::size_t completed = 0;

        auto push_ready = [&](std::int64_t up_to_time) {
            for (std::size_t i = 0; i < n; ++i) {
                if (!pushed[i] && runtime[i].unmet_deps == 0 && runtime[i].earliest_ready <= up_to_time) {
                    pushed[i] = true;
                    heap.push(i);
                }
            }
        };

        push_ready(current_time);

        while (completed < n) {
            if (heap.empty()) {
                std::int64_t next_ready = std::numeric_limits<std::int64_t>::max();
                for (std::size_t i = 0; i < n; ++i) {
                    if (!pushed[i] && runtime[i].unmet_deps == 0) {
                        next_ready = std::min(next_ready, runtime[i].earliest_ready);
                    }
                }
                current_time = next_ready;
                push_ready(current_time);
                continue;
            }

            const std::size_t idx = heap.pop();
            const auto& job = request.jobs[idx];

            const std::int64_t earliest_start = std::max(current_time, runtime[idx].earliest_ready);
            auto [res_id, start_time] = assign_resource(idx, earliest_start, job.burst_duration);
            const std::int64_t end_time = start_time + job.burst_duration;

            if (request.resources.empty()) {
                current_time = end_time;
            } else {
                // Advance global clock to start_time; never expose unarrived jobs prematurely
                current_time = std::max(current_time, start_time);
            }

            total_busy_time += job.burst_duration;
            runtime[idx].completion = end_time;
            runtime[idx].scheduled = true;
            completed++;

            for (std::size_t dep_idx : dependents[idx]) {
                runtime[dep_idx].unmet_deps--;
                runtime[dep_idx].earliest_ready = std::max(runtime[dep_idx].earliest_ready, end_time);
            }
            push_ready(current_time);

            ScheduledItem item;
            item.job_id = job.id;
            item.resource_id = res_id;
            item.start_time = start_time;
            item.end_time = end_time;
            item.waiting_time = start_time - job.arrival_time;
            item.turnaround_time = end_time - job.arrival_time;
            item.response_time = start_time - job.arrival_time;
            item.deadline_missed = (job.deadline > 0 && end_time > job.deadline);
            if (item.deadline_missed) {
                response.warnings.push_back("Job '" + job.id + "' missed deadline " + std::to_string(job.deadline));
            }
            response.schedule.push_back(std::move(item));
        }
    }

    // Compute aggregate metrics safely
    double sum_wait = 0.0;
    double sum_turnaround = 0.0;
    double sum_response = 0.0;
    std::int64_t min_start = std::numeric_limits<std::int64_t>::max();
    std::int64_t max_end = 0;
    std::size_t deadline_misses = 0;

    for (const auto& item : response.schedule) {
        sum_wait += static_cast<double>(item.waiting_time);
        sum_turnaround += static_cast<double>(item.turnaround_time);
        sum_response += static_cast<double>(item.response_time);
        min_start = std::min(min_start, item.start_time);
        max_end = std::max(max_end, item.end_time);
        if (item.deadline_missed) {
            deadline_misses++;
        }
    }

    const double count_d = static_cast<double>(response.schedule.size());
    const std::int64_t makespan = max_end > 0 ? max_end : 0;
    const std::int64_t active_span = (max_end > min_start) ? (max_end - min_start) : max_end;

    response.status = "success";
    response.metrics.total_jobs = n;
    response.metrics.completed_jobs = response.schedule.size();
    response.metrics.average_waiting_time = count_d > 0.0 ? sum_wait / count_d : 0.0;
    response.metrics.average_turnaround_time = count_d > 0.0 ? sum_turnaround / count_d : 0.0;
    response.metrics.average_response_time = count_d > 0.0 ? sum_response / count_d : 0.0;
    response.metrics.makespan = makespan;
    response.metrics.throughput = active_span > 0 ? count_d / static_cast<double>(active_span) : 0.0;
    response.metrics.deadline_misses = deadline_misses;
    const std::size_t res_count = request.resources.empty() ? 1 : request.resources.size();
    const double total_capacity = static_cast<double>(active_span) * static_cast<double>(res_count);
    response.metrics.cpu_utilization = total_capacity > 0.0
        ? std::min(100.0, (static_cast<double>(total_busy_time) / total_capacity) * 100.0)
        : 0.0;

    return response;
}

}  // namespace intellisched

#include "intellisched/scheduler.hpp"
#include <chrono>
#include <iomanip>
#include <iostream>
#include <random>
#include <vector>

using namespace intellisched;

namespace {
std::vector<Job> generate_deterministic_workload(std::size_t count, std::uint32_t seed) {
    std::mt19937 rng(seed);
    std::uniform_int_distribution<std::int64_t> arrival_dist(0, 200);
    std::uniform_int_distribution<std::int64_t> burst_dist(1, 50);
    std::uniform_int_distribution<std::int32_t> prio_dist(1, 10);

    std::vector<Job> jobs;
    jobs.reserve(count);
    for (std::size_t i = 0; i < count; ++i) {
        Job j;
        j.id = "bench-" + std::to_string(i);
        j.name = j.id;
        j.arrival_time = arrival_dist(rng);
        j.burst_duration = burst_dist(rng);
        j.priority = prio_dist(rng);
        j.deadline = j.arrival_time + j.burst_duration * 3;
        jobs.push_back(std::move(j));
    }
    return jobs;
}
}  // namespace

int main() {
    const std::vector<std::size_t> workload_sizes = {100, 1000, 10000};
    const int repetitions = 5;
    const std::vector<Algorithm> algos = {
        Algorithm::FCFS, Algorithm::SJF, Algorithm::PRIORITY, Algorithm::ROUND_ROBIN, Algorithm::EDF
    };

    const Scheduler scheduler;
    std::cout << "WorkloadSize,Algorithm,AvgRuntimeMs,AvgWaitTime,AvgTurnaroundTime,Throughput,DeadlineMisses\n";

    for (std::size_t workload_size : workload_sizes) {
        const auto jobs = generate_deterministic_workload(workload_size, 42u);
        for (Algorithm algo : algos) {
            double total_ms = 0.0;
            SchedulingMetrics last_metrics{};
            for (int r = 0; r < repetitions; ++r) {
                ScheduleRequest req;
                req.algorithm = algo;
                req.time_quantum = 10;
                req.jobs = jobs;

                const auto start = std::chrono::steady_clock::now();
                const auto res = scheduler.execute(req);
                const auto end = std::chrono::steady_clock::now();

                total_ms += std::chrono::duration<double, std::milli>(end - start).count();
                last_metrics = res.metrics;
            }

            std::cout << workload_size << ","
                      << to_string(algo) << ","
                      << std::fixed << std::setprecision(3) << (total_ms / repetitions) << ","
                      << last_metrics.average_waiting_time << ","
                      << last_metrics.average_turnaround_time << ","
                      << last_metrics.throughput << ","
                      << last_metrics.deadline_misses << "\n";
        }
    }
    return 0;
}

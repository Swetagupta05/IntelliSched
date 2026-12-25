#include "intellisched/scheduler.hpp"
#include <gtest/gtest.h>

using namespace intellisched;

namespace {
Job make_job(std::string id, std::int64_t arrival, std::int64_t burst, std::int32_t priority = 1, std::int64_t deadline = 0) {
    Job j;
    j.id = std::move(id);
    j.name = j.id;
    j.arrival_time = arrival;
    j.burst_duration = burst;
    j.priority = priority;
    j.deadline = deadline;
    return j;
}
}  // namespace

TEST(SchedulerTest, EmptyInputReturnsZeroMetrics) {
    Scheduler s;
    ScheduleRequest req;
    req.algorithm = Algorithm::FCFS;
    const auto res = s.execute(req);
    EXPECT_EQ(res.status, "success");
    EXPECT_EQ(res.metrics.total_jobs, 0u);
    EXPECT_DOUBLE_EQ(res.metrics.average_waiting_time, 0.0);
}

TEST(SchedulerTest, FcfsDeterministicOrder) {
    Scheduler s;
    ScheduleRequest req;
    req.algorithm = Algorithm::FCFS;
    req.jobs = {make_job("J2", 2, 4), make_job("J1", 0, 5), make_job("J3", 2, 2)};

    const auto res = s.execute(req);
    ASSERT_EQ(res.schedule.size(), 3u);
    EXPECT_EQ(res.schedule[0].job_id, "J1");
    EXPECT_EQ(res.schedule[1].job_id, "J2");
    EXPECT_EQ(res.schedule[2].job_id, "J3");
    EXPECT_EQ(res.metrics.makespan, 11);
}

TEST(SchedulerTest, SjfPicksShortestAvailableJob) {
    Scheduler s;
    ScheduleRequest req;
    req.algorithm = Algorithm::SJF;
    req.jobs = {make_job("J1", 0, 8), make_job("J2", 0, 2), make_job("J3", 0, 4)};

    const auto res = s.execute(req);
    EXPECT_EQ(res.schedule[0].job_id, "J2");
    EXPECT_EQ(res.schedule[1].job_id, "J3");
    EXPECT_EQ(res.schedule[2].job_id, "J1");
    EXPECT_DOUBLE_EQ(res.metrics.average_waiting_time, (0.0 + 2.0 + 6.0) / 3.0);
}

TEST(SchedulerTest, PrioritySchedulingOrdersByPriority) {
    Scheduler s;
    ScheduleRequest req;
    req.algorithm = Algorithm::PRIORITY;
    req.jobs = {make_job("J1", 0, 4, 3), make_job("J2", 0, 4, 1), make_job("J3", 0, 4, 2)};

    const auto res = s.execute(req);
    EXPECT_EQ(res.schedule[0].job_id, "J2");
    EXPECT_EQ(res.schedule[1].job_id, "J3");
    EXPECT_EQ(res.schedule[2].job_id, "J1");
}

TEST(SchedulerTest, RoundRobinTimeSlicing) {
    Scheduler s;
    ScheduleRequest req;
    req.algorithm = Algorithm::ROUND_ROBIN;
    req.time_quantum = 2;
    req.jobs = {make_job("J1", 0, 5), make_job("J2", 0, 3)};

    const auto res = s.execute(req);
    ASSERT_EQ(res.schedule.size(), 2u);
    // J1: [0,2], J2: [2,4], J1: [4,6], J2: [6,7], J1: [7,8]
    EXPECT_EQ(res.schedule[0].job_id, "J2");
    EXPECT_EQ(res.schedule[0].end_time, 7);
    EXPECT_EQ(res.schedule[1].job_id, "J1");
    EXPECT_EQ(res.schedule[1].end_time, 8);
}

TEST(SchedulerTest, EdfTracksDeadlineMisses) {
    Scheduler s;
    ScheduleRequest req;
    req.algorithm = Algorithm::EDF;
    req.jobs = {make_job("J1", 0, 6, 1, 5), make_job("J2", 0, 3, 1, 4)};

    const auto res = s.execute(req);
    EXPECT_EQ(res.schedule[0].job_id, "J2");
    EXPECT_FALSE(res.schedule[0].deadline_missed);
    EXPECT_EQ(res.schedule[1].job_id, "J1");
    EXPECT_TRUE(res.schedule[1].deadline_missed);
    EXPECT_EQ(res.metrics.deadline_misses, 1u);
}

TEST(SchedulerTest, RejectsInvalidInputsAndCycles) {
    Scheduler s;
    ScheduleRequest req;
    req.jobs = {make_job("J1", 0, 0)};
    EXPECT_THROW((void)s.execute(req), ValidationException);

    req.jobs = {make_job("J1", 0, 5), make_job("J2", 0, 5)};
    req.jobs[0].dependencies = {"J2"};
    req.jobs[1].dependencies = {"J1"};
    EXPECT_THROW((void)s.execute(req), ValidationException);
}

TEST(SchedulerTest, SjfWithResourcesDoesNotSelectUnarrivedShortJobPrematurely) {
    Scheduler s;
    ScheduleRequest req;
    req.algorithm = Algorithm::SJF;
    req.jobs = {
        make_job("J1_LongArrivedAt0", 0, 10),
        make_job("J2_ShortArrivedAt5", 5, 2)
    };
    Resource r;
    r.id = "res-1";
    r.name = "Node 1";
    r.available_from = 0;
    req.resources = {r};

    const auto res = s.execute(req);
    ASSERT_EQ(res.schedule.size(), 2u);
    EXPECT_EQ(res.schedule[0].job_id, "J1_LongArrivedAt0");
    EXPECT_EQ(res.schedule[0].start_time, 0);
    EXPECT_EQ(res.schedule[1].job_id, "J2_ShortArrivedAt5");
    EXPECT_EQ(res.schedule[1].start_time, 10);
}

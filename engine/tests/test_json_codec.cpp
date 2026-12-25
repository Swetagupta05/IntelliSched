#include "intellisched/json_codec.hpp"
#include "intellisched/scheduler.hpp"
#include <gtest/gtest.h>

using namespace intellisched;

TEST(JsonCodecTest, RoundTripRequestAndResponse) {
    const std::string payload = R"({
        "contractVersion": "1.0",
        "algorithm": "SJF",
        "jobs": [
            {"id": "j1", "name": "Job 1", "arrivalTime": 0, "burstDuration": 5, "priority": 1, "deadline": 10},
            {"id": "j2", "name": "Job 2", "arrivalTime": 0, "burstDuration": 2, "priority": 2, "deadline": 8}
        ]
    })";

    const auto req = JsonCodec::decode_request(payload);
    EXPECT_EQ(req.algorithm, Algorithm::SJF);
    EXPECT_EQ(req.jobs.size(), 2u);

    const Scheduler s;
    const auto res = s.execute(req);
    const std::string encoded = JsonCodec::encode_response(res);
    EXPECT_NE(encoded.find("\"status\":\"success\""), std::string::npos);
    EXPECT_NE(encoded.find("\"jobId\":\"j2\""), std::string::npos);
}

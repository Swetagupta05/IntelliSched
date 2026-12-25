#pragma once

#include "intellisched/models.hpp"

namespace intellisched {

class Scheduler {
public:
    [[nodiscard]] ScheduleResponse execute(const ScheduleRequest& request) const;
};

[[nodiscard]] std::string to_string(Algorithm algo);
[[nodiscard]] Algorithm parse_algorithm(const std::string& value);

}  // namespace intellisched

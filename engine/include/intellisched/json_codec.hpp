#pragma once

#include "intellisched/models.hpp"
#include <string>

namespace intellisched {

class JsonCodec {
public:
    [[nodiscard]] static ScheduleRequest decode_request(const std::string& json_text);
    [[nodiscard]] static std::string encode_response(const ScheduleResponse& response);
    [[nodiscard]] static std::string encode_error(const std::string& code, const std::string& message);
};

}  // namespace intellisched

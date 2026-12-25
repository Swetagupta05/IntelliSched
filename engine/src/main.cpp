#include "intellisched/json_codec.hpp"
#include "intellisched/scheduler.hpp"
#include <iostream>
#include <sstream>
#include <string>

int main() {
    std::ios::sync_with_stdio(false);
    std::cin.tie(nullptr);

    std::ostringstream buffer;
    buffer << std::cin.rdbuf();
    const std::string input = buffer.str();

    if (input.empty()) {
        std::cout << intellisched::JsonCodec::encode_error("EMPTY_INPUT", "No JSON payload provided on stdin") << '\n';
        return 2;
    }

    try {
        const auto request = intellisched::JsonCodec::decode_request(input);
        const intellisched::Scheduler scheduler;
        const auto response = scheduler.execute(request);
        std::cout << intellisched::JsonCodec::encode_response(response) << '\n';
        return 0;
    } catch (const intellisched::ValidationException& ex) {
        std::cout << intellisched::JsonCodec::encode_error(ex.code(), ex.what()) << '\n';
        return 1;
    } catch (const std::exception& ex) {
        std::cerr << "Engine error: " << ex.what() << '\n';
        std::cout << intellisched::JsonCodec::encode_error("PARSE_ERROR", ex.what()) << '\n';
        return 2;
    }
}

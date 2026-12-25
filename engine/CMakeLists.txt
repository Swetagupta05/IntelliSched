cmake_minimum_required(VERSION 3.20)
project(IntelliSchedEngine VERSION 1.0.0 LANGUAGES CXX)

set(CMAKE_CXX_STANDARD 20)
set(CMAKE_CXX_STANDARD_REQUIRED ON)
set(CMAKE_CXX_EXTENSIONS OFF)

include(FetchContent)

FetchContent_Declare(
  nlohmann_json
  GIT_REPOSITORY https://github.com/nlohmann/json.git
  GIT_TAG v3.11.3
)
FetchContent_MakeAvailable(nlohmann_json)

FetchContent_Declare(
  googletest
  GIT_REPOSITORY https://github.com/google/googletest.git
  GIT_TAG v1.14.0
)
set(gtest_force_shared_crt ON CACHE BOOL "" FORCE)
FetchContent_MakeAvailable(googletest)

add_library(intellisched_core STATIC
  src/dependency_graph.cpp
  src/scheduler.cpp
  src/json_codec.cpp
)

target_include_directories(intellisched_core PUBLIC
  ${CMAKE_CURRENT_SOURCE_DIR}/include
)

target_link_libraries(intellisched_core PUBLIC
  nlohmann_json::nlohmann_json
)

if(MSVC)
  target_compile_options(intellisched_core PRIVATE /W4 /WX)
else()
  target_compile_options(intellisched_core PRIVATE -Wall -Wextra -Wpedantic -Werror)
endif()

add_executable(intellisched_engine src/main.cpp)
target_link_libraries(intellisched_engine PRIVATE intellisched_core)

add_executable(intellisched_benchmarks benchmarks/scheduler_benchmark.cpp)
target_link_libraries(intellisched_benchmarks PRIVATE intellisched_core)

enable_testing()
add_executable(intellisched_tests
  tests/test_data_structures.cpp
  tests/test_dependency_graph.cpp
  tests/test_scheduler_algorithms.cpp
  tests/test_json_codec.cpp
)
target_link_libraries(intellisched_tests PRIVATE intellisched_core GTest::gtest_main)

include(GoogleTest)
gtest_discover_tests(intellisched_tests)

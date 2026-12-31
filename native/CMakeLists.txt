cmake_minimum_required(VERSION 3.25)

project(FluentRRAAirNative LANGUAGES CXX)

if(NOT WIN32 OR NOT CMAKE_SIZEOF_VOID_P EQUAL 8)
    message(FATAL_ERROR "Fluent.RRA Air is an x64 Windows-only launcher.")
endif()

set(CMAKE_CXX_STANDARD 20)
set(CMAKE_CXX_STANDARD_REQUIRED ON)
set(CMAKE_CXX_EXTENSIONS OFF)

# Keep the native helper DLL self-contained so the portable release does not
# require a separately installed Visual C++ runtime matching this toolset.
set(CMAKE_MSVC_RUNTIME_LIBRARY "MultiThreaded$<$<CONFIG:Debug>:Debug>")

add_library(Fluent.RRA.Air.Host SHARED
    src/AirHostEngine.cpp
    src/ServerConfig.cpp
)
target_include_directories(Fluent.RRA.Air.Host
    PUBLIC "${CMAKE_CURRENT_SOURCE_DIR}/include"
    PRIVATE "${CMAKE_CURRENT_SOURCE_DIR}/src"
)
target_compile_definitions(Fluent.RRA.Air.Host PRIVATE UNICODE _UNICODE NOMINMAX WIN32_LEAN_AND_MEAN _CRT_SECURE_NO_WARNINGS)
target_compile_options(Fluent.RRA.Air.Host PRIVATE /W4 /permissive- /EHsc /utf-8)
set_target_properties(Fluent.RRA.Air.Host PROPERTIES
    OUTPUT_NAME "Fluent.RRA.Air.Host"
    RUNTIME_OUTPUT_DIRECTORY "${CMAKE_BINARY_DIR}/bin"
    ARCHIVE_OUTPUT_DIRECTORY "${CMAKE_BINARY_DIR}/lib"
)

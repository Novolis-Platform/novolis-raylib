cmake_minimum_required(VERSION 3.24)
project(novolis_scene_nvenc C)

set(CMAKE_C_STANDARD 99)

add_library(novolis_scene_nvenc SHARED novolis_scene_nvenc.c)
target_include_directories(novolis_scene_nvenc PRIVATE "${CMAKE_CURRENT_SOURCE_DIR}")
set_target_properties(novolis_scene_nvenc PROPERTIES OUTPUT_NAME "novolis_scene_nvenc")

if(WIN32)
  set(_OUT "${CMAKE_CURRENT_SOURCE_DIR}/out")
  set_target_properties(novolis_scene_nvenc PROPERTIES
    RUNTIME_OUTPUT_DIRECTORY_DEBUG "${_OUT}"
    RUNTIME_OUTPUT_DIRECTORY_RELEASE "${_OUT}"
    RUNTIME_OUTPUT_DIRECTORY_RELWITHDEBINFO "${_OUT}"
    RUNTIME_OUTPUT_DIRECTORY_MINSIZEREL "${_OUT}")
else()
  set_target_properties(novolis_scene_nvenc PROPERTIES LIBRARY_OUTPUT_DIRECTORY "${CMAKE_CURRENT_SOURCE_DIR}/out")
  target_link_libraries(novolis_scene_nvenc PRIVATE dl)
endif()

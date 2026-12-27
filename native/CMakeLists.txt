# Copyright (c) 2026 Thomas Guenther
#
# This Source Code Form is subject to the terms of the Mozilla Public
# License, v. 2.0. If a copy of the MPL was not distributed with this
# file, You can obtain one at https://mozilla.org/MPL/2.0/.
#
# See the "License" section in README.md for details.

cmake_minimum_required(VERSION 3.25)
project(PluginAtlasNative LANGUAGES CXX)
set(CMAKE_MSVC_RUNTIME_LIBRARY "MultiThreaded$<$<CONFIG:Debug>:Debug>")
if(NOT WIN32)
    message(FATAL_ERROR "The initial scanner supports Windows only.")
endif()
if(NOT CMAKE_SIZEOF_VOID_P EQUAL 8 OR NOT CMAKE_GENERATOR_PLATFORM STREQUAL "x64")
    message(FATAL_ERROR "The initial scanner supports x64 only; configure with -A x64.")
endif()
set(VST3_SDK_ROOT "" CACHE PATH "Steinberg VST3 SDK checkout with base, cmake, pluginterfaces and public.sdk")
if(NOT EXISTS "${VST3_SDK_ROOT}/public.sdk/source/vst/hosting/module.h")
    message(FATAL_ERROR "Set VST3_SDK_ROOT to a complete SDK checkout.")
endif()
set(SMTG_USE_STATIC_CRT ON CACHE BOOL "" FORCE)
set(SMTG_ENABLE_VSTGUI_SUPPORT OFF CACHE BOOL "" FORCE)
set(SMTG_ENABLE_VST3_PLUGIN_EXAMPLES OFF CACHE BOOL "" FORCE)
set(SMTG_ENABLE_VST3_HOSTING_EXAMPLES OFF CACHE BOOL "" FORCE)
set(SMTG_ADD_VST3_UTILITIES OFF CACHE BOOL "" FORCE)
add_subdirectory("${VST3_SDK_ROOT}" vst3sdk EXCLUDE_FROM_ALL)

add_executable(PluginAtlas.Scanner.Native
    Features/InspectPlugin/main.cpp
    "${VST3_SDK_ROOT}/public.sdk/source/vst/hosting/module_win32.cpp")
target_compile_features(PluginAtlas.Scanner.Native PRIVATE cxx_std_17)
target_compile_options(PluginAtlas.Scanner.Native PRIVATE /utf-8)
target_link_libraries(PluginAtlas.Scanner.Native PRIVATE sdk_hosting ole32)

option(PLUGINATLAS_BUILD_TEST_FIXTURES "Build synthetic plugin fixtures" OFF)
if(PLUGINATLAS_BUILD_TEST_FIXTURES)
    add_library(MetadataFixture MODULE tests/MetadataFixture.cpp
        "${VST3_SDK_ROOT}/public.sdk/source/main/pluginfactory.cpp")
    target_link_libraries(MetadataFixture PRIVATE sdk_common)
    target_compile_options(MetadataFixture PRIVATE /utf-8)
    foreach(mode IN ITEMS Hang Crash)
        add_library(${mode}Fixture MODULE tests/FailureFixture.cpp)
        target_compile_definitions(${mode}Fixture PRIVATE FIXTURE_${mode})
    endforeach()
    foreach(fixture IN ITEMS MetadataFixture HangFixture CrashFixture)
        set_target_properties(${fixture} PROPERTIES PREFIX "" SUFFIX ".vst3")
    endforeach()
endif()

